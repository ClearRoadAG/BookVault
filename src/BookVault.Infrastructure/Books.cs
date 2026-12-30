using BookVault.Application;
using BookVault.Domain;
using static BookVault.Application.Work;
namespace BookVault.Infrastructure;

internal sealed partial class LocalDatabase : IBooks
{
    public Task<Books> Book(Guid company, int revision=0, Command? change=null)
    {
        var input = change is null ? null : change with { Lines=change.Lines?.ToArray() };
        return Atomic(q =>
        {
            var actor=Guard(q,company,"transactions.view");
            // The unified projection includes both party directories and complete financial reports.
            Guard(q,company,"customers.view");
            Guard(q,company,"vendors.view");
            Guard(q,company,"reports.view");
            var profile=q.Read("SELECT Profile_Currency,Profile_Precision FROM Companies WHERE Id=$0",
                r=>(Currency:r.GetString(0),Scale:r.GetInt32(1)),company).Single();
            var history=q.Read("SELECT Payload FROM Books WHERE Company=$0 ORDER BY Revision",
                r=>Parse<Entry>(r.GetString(0)),company).ToArray();
            var books=new Books(profile.Currency,history);
            if(input is null) return books;
            Guard(q,company,input.Action switch {
                Invoice or Bill or Payment => "transactions.create",
                Approve or Post or Credit or Journal => "transactions.edit",
                _ => "company.manage" });
            if(revision!=history.Length) throw new ArgumentException("Books changed. Refresh before saving.");
            var entry=BuildEntry(books,input,profile.Scale,actor.User,Now);
            q.Write("INSERT INTO Books VALUES($0,$1,$2,$3,$4)",company,revision+1,actor.User,entry.At,Json(entry));
            return books with {Events=[..history,entry]};
        });
    }

    private static Entry BuildEntry(Books books,Command c,int scale,Guid actor,long at)
    {
        static void Require(bool ok,string message)
        {
            if(!ok) throw new ArgumentException(message);
        }
        static void Key(string s) => Require(s.Length is >0 and <=40 && s.All(x=>char.IsAsciiLetterOrDigit(x)||x is '-' or '_'),
            "Use 1–40 letters, digits, hyphens or underscores for numbers.");
        decimal Exact(decimal value) { Money.Encode(value,scale); return value; }
        decimal Round(decimal value) => Money.Round(value,scale);
        var h=books.Events;
        var n=c.Number;
        Key(n);
        Require(c.Date!=default && Json(c).Length<=100000,"Check date or reduce record size.");
        var accounts=books.Masters(Account).ToDictionary(a=>a.Number);
        Command Active(string id,params string[] classes)
        {
            var a=accounts.GetValueOrDefault(id);
            Require(a!=null && !a.Inactive && (classes.Length==0 || classes.Contains(a.Class)), $"Invalid or inactive account {id}. Expected {string.Join("/",classes)}.");
            return a!;
        }
        var legs=new List<Leg>();
        var taxes=new List<Charge>();
        decimal total=0, change=0;
        string party="",doc="";
        Command? snapshot=null;
        var closed=h.LastOrDefault(e=>e.Input.Action==Close)?.Input.Date??default;
        if(c.Action is not (Account or Customer or Vendor)) Require(c.Date>closed,"Period closed.");
        var master=c.Action is Account or Customer or Vendor or Tax;
        if(!master && c.Action is not (Approve or Post))
            Require(!h.Any(e=>e.Input.Number==n && e.Input.Action is not (Account or Customer or Vendor or Tax)),"Transaction number already used.");
        if(c.Action is Account or Customer or Vendor) ValidateName(c.Name);
        // A document control account may never double as cash, input tax or a manual journal account.
        var controls=h.Where(x=>x.Input.Action is Invoice or Bill).Select(x=>x.Input.Account).ToHashSet();
        void Ordinary(string id)=>Require(!controls.Contains(id),"Reserved document control account.");
        void CheckPosting(IEnumerable<Leg> rows)
        {
            foreach(var row in rows) { Active(row.Account); Exact(row.Signed); }
            Require(rows.Sum(l=>l.Signed)==0 && rows.Any(l=>l.Signed>0),"Journal must balance.");
        }
        switch(c.Action)
        {
            case Account:
                Require(c.Class is "Asset" or "Liability" or "Equity" or "Income" or "Expense","Choose an account class.");
                ValidateName(c.Subtype);
                if(accounts.TryGetValue(n,out var old))
                    Require(old.Class==c.Class && old.Subtype==c.Subtype,"Class and subtype are permanent.");
                for(var p=c.Parent;p!="";p=Active(p,c.Class).Parent) Require(p!=n,"Circular parent.");
                if(c.Inactive) Require(!accounts.Values.Any(a=>a.Parent==n && !a.Inactive) &&
                    !h.GroupBy(e=>e.Document).Any(g=>g.Sum(e=>e.DueChange)!=0 && g.Any(e=>e.Input.Action==Post && e.Input.Account==n)),
                    "Deactivate children and settle control balances first.");
                break;
            case Customer: case Vendor:
                Require(c.Terms is >=0 and <=3650 && Exact(c.Limit)>=0,"Invalid terms or credit limit.");
                Require(!h.Any(e=>e.Input.Number==n && e.Input.Action==(c.Action==Customer?Vendor:Customer)),"Party number in use.");
                break;
            case Tax:
                Require(c.Class is "GST" or "HST" or "PST" && c.Amount is >=0 and <=100 && decimal.Round(c.Amount,4)==c.Amount,"Check tax class or percentage.");
                Active(c.Account,"Liability"); Active(c.Offset,"Asset","Expense");
                Require(!h.Any(e=>e.Input.Action==Tax && e.Input.Number==n && e.Input.Date==c.Date),"Effective date already defined.");
                break;
            case Invoice: case Bill:
            {
                bool sale=c.Action==Invoice;
                doc=n; party=c.Party;
                snapshot=books.Masters(sale?Customer:Vendor).SingleOrDefault(x=>x.Number==party && !x.Inactive)
                    ?? throw new ArgumentException("Select an active party.");
                Active(c.Account,sale?"Asset":"Liability");
                Require(controls.Contains(c.Account) || !h.Any(e=>e.Legs.Any(l=>l.Account==c.Account)),
                    "Use a dedicated, unused receivable or payable account.");
                controls.Add(c.Account);
                Require(c.Due>=c.Date && c.Lines is {Length:>0},"Enter lines and a valid due date.");
                if(!sale) Require(!string.IsNullOrWhiteSpace(c.Reference) && !h.Any(e=>e.Input.Action==Bill && e.Party==party &&
                    string.Equals(e.Input.Reference.Trim(),c.Reference.Trim(),StringComparison.OrdinalIgnoreCase)),"Enter a unique vendor reference.");
                int i=0;
                foreach(var l in c.Lines!)
                {
                    i++;
                    ValidateName(l.Description);
                    Active(l.Account,sale?"Income":"Expense");
                    Require(l.Quantity is >0 and <=1000000 && decimal.Round(l.Quantity,6)==l.Quantity &&
                        Exact(l.Price) is >0 and <=1000000000 && Exact(l.Discount)>=0,"Invalid quantity, price or discount.");
                    var gross=Round(l.Quantity*l.Price)-l.Discount;
                    Require(gross>0,"Discount must leave a positive line.");
                    var codes=l.Taxes==""?Array.Empty<string>():l.Taxes.Split(',',StringSplitOptions.TrimEntries);
                    var rates=codes.Select(code=>h.Select(e=>e.Input).Where(t=>t.Action==Tax && t.Number==code && t.Date<=c.Date)
                        .MaxBy(t=>t.Date)??throw new ArgumentException("Missing effective tax "+code)).ToArray();
                    Require(rates.DistinctBy(t=>t.Class).Count()==rates.Length && !(rates.Length>1 && rates.Any(t=>t.Class=="HST")),"Conflicting taxes.");
                    decimal basis=l.Inclusive?gross*100/(100+rates.Sum(t=>t.Amount)):gross;
                    decimal tax=0;
                    foreach(var rate in rates)
                    {
                        var amount=Round(basis*rate.Amount/100);
                        tax+=amount;
                        taxes.Add(new(i,rate.Number,rate.Class,rate.Amount,amount));
                        Ordinary(sale?rate.Account:rate.Offset);
                        legs.Add(new(sale?rate.Account:rate.Offset,sale?-amount:amount,rate.Number));
                    }
                    decimal net=l.Inclusive?gross-tax:gross;
                    Require(net>0,"Net line too small.");
                    legs.Add(new(l.Account,sale?-net:net,l.Description));
                    total+=net+tax;
                }
                legs.Add(new(c.Account,sale?total:-total,n));
                CheckPosting(legs);
                break;
            }
            case Approve: case Post: case Payment: case Credit:
            {
                doc=c.Action is Approve or Post?n:c.Reference;
                var draft=h.SingleOrDefault(e=>e.Document==doc && e.Input.Action is Invoice or Bill)
                    ?? throw new ArgumentException("Unknown document.");
                var d=draft.Input;
                var sale=d.Action==Invoice;
                party=draft.Party;
                var related=h.Where(e=>e.Document==doc).ToArray();
                bool posted=related.Any(e=>e.Input.Action==Post);
                Require(c.Date>=d.Date,"Date precedes document.");
                if(c.Action==Approve)
                {
                    Require(d.Date>closed && !related.Any(e=>e.Input.Action==Approve),"Closed or already approved.");
                    break;
                }
                if(c.Action==Post)
                {
                    Require(!posted && d.Date>closed && related.Any(e=>e.Input.Action==Approve),"Check approval, period or duplicate posting.");
                    var current=books.Masters(sale?Customer:Vendor).Single(x=>x.Number==party);
                    Require(!current.Inactive && (!sale || current.Limit==0 || h.Where(e=>e.Party==party).Sum(e=>e.DueChange)+draft.Total<=current.Limit),"Inactive or over credit limit.");
                    c=c with {Date=d.Date,Account=d.Account};
                    legs.AddRange(draft.Legs); taxes.AddRange(draft.Taxes);
                    total=change=draft.Total;
                    break;
                }
                Require(posted && c.Date>=related.Where(e=>e.Legs.Length>0).Max(e=>e.Input.Date) && Exact(c.Amount)>0 && c.Amount<=related.Sum(e=>e.DueChange),"Check posting, settlement date and remaining balance.");
                total=c.Amount; change=-total;
                if(c.Action==Payment)
                {
                    Active(c.Account,"Asset"); Ordinary(c.Account);
                    Require(c.Account!=d.Account,"Choose a separate bank account.");
                    legs.Add(new(c.Account,sale?total:-total,n));
                    legs.Add(new(d.Account,sale?-total:total,doc));
                }
                else
                {
                    // Allocate the cumulative credit across the original frozen lines.
                    var undone=related.Where(e=>e.Input.Action==Reverse).Select(e=>e.Input.Reference).ToHashSet();
                    var credits=related.Where(e=>e.Input.Action==Credit && !undone.Contains(e.Input.Number)).ToArray();
                    var remaining=draft.Total-credits.Sum(e=>e.Total);
                    var left=total;
                    int index=0, taxIndex=0;
                    foreach(var item in d.Lines!)
                    {
                        void Allocate(bool tax)
                        {
                            var l=draft.Legs[index];
                            var available=Math.Abs(l.Signed+credits.Sum(e=>e.Legs[index].Signed));
                            var part=remaining==0?0:Math.Clamp(Round(available/remaining*left),
                                Math.Max(0,left-(remaining-available)),Math.Min(left,available));
                            legs.Add(l with {Signed=sale?part:-part});
                            if(tax) taxes.Add(draft.Taxes[taxIndex++] with {Value=-part});
                            remaining-=available; left-=part; index++;
                        }
                        if(item.Taxes!="") foreach(var code in item.Taxes.Split(',')) Allocate(true);
                        Allocate(false);
                    }
                    legs.Add(new(d.Account,sale?-total:total,doc));
                }
                break;
            }
            case Opening: case Journal:
                Ordinary(c.Account); Ordinary(c.Offset);
                Active(c.Account); Active(c.Offset,c.Action==Opening?["Equity"]:[]);
                Require(c.Account!=c.Offset && Exact(c.Amount)!=0,"Use distinct accounts and a nonzero amount.");
                ValidateName(c.Name);
                if(c.Action==Opening) Require(!h.Any(e=>e.Legs.Any(l=>l.Account==c.Account)),"Account already used.");
                legs.Add(new(c.Account,c.Amount,c.Name)); legs.Add(new(c.Offset,-c.Amount,c.Name));
                total=Math.Abs(c.Amount);
                break;
            case Reverse:
                ValidateName(c.Name);
                var original=h.SingleOrDefault(e=>e.Input.Number==c.Reference && e.Input.Action is Payment or Credit or Journal or Opening or Post)
                    ?? throw new ArgumentException("Select a payment, credit, journal, opening or posting.");
                doc=original.Document; party=original.Party;
                Require(c.Date>=original.Input.Date && !h.Any(e=>e.Input.Action==Reverse && e.Input.Reference==c.Reference)
                    && (doc=="" || c.Date>=h.Where(e=>e.Document==doc && e.Legs.Length>0).Max(e=>e.Input.Date))
                    && (original.Input.Action!=Post || h.Where(e=>e.Document==doc).Sum(e=>e.DueChange)==original.Total),
                    "Already reversed, later activity or settled document.");
                legs.AddRange(original.Legs.Select(l=>l with {Signed=-l.Signed}));
                taxes.AddRange(original.Taxes.Select(t=>t with {Value=-t.Value}));
                total=original.Total; change=-original.DueChange;
                break;
            case Close: break;
            default: throw new ArgumentException("Unknown operation.");
        }
        if(legs.Count>0) CheckPosting(legs);
        return new(c,actor,at,legs.ToArray(),taxes.ToArray(),Exact(total),party,doc,change,snapshot);
    }
}
