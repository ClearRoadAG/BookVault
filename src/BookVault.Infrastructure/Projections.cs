using BookVault.Application;
using System.Globalization;
using static BookVault.Application.Work;
namespace BookVault.Infrastructure;

internal sealed partial class LocalDatabase
{
    Guid GuardBooks(Query q,Guid id)
    {
        var user=Guard(q,id,"transactions.view").User;
        foreach(var right in new[]{"customers.view","vendors.view","reports.view"}) Guard(q,id,right);
        return user;
    }

    static int Head(Query q,Guid id)=>Convert.ToInt32(q.One("SELECT max(Revision) FROM Books WHERE Company=$0",id) is long n?n:0);
    static Entry[] History(Query q,Guid id)=>q.Read("SELECT Payload FROM Books WHERE Company=$0 ORDER BY Revision",
        r=>Parse<Entry>(r.GetString(0)),id);

    static Command Assign(Query q,Guid id,Command c)
    {
        if(c.Number!="" || c.Action is not (Invoice or Credit or Bill or Payment or Journal or CompleteBank or Customer or Vendor)) return c;
        var prefix=c.Action+"-";
        var settings=q.Read("SELECT Payload FROM Books INDEXED BY BookKind WHERE Company=$0 AND json_extract(Payload,'$.Input.Action')=$1 ORDER BY Revision DESC",
            r=>Parse<Entry>(r.GetString(0)).Input,id,(int)Series);
        prefix=settings.FirstOrDefault(x=>x.Class==c.Action.ToString())?.Name??prefix;
        for(long next=Head(q,id)+1L;;next++)
        {
            var number=prefix+next.ToString("D6",CultureInfo.InvariantCulture);
            if(q.One("SELECT 1 FROM Books INDEXED BY BookNumber WHERE Company=$0 AND json_extract(Payload,'$.Input.Number')=$1",id,number)==null)
                return c with {Number=number};
        }
    }

    // UNION revision keys so an entry satisfying several predicates is validated once.
    static Entry[] ContextFor(Query q,Guid id,Command c)
    {
        if(c.Action is Customer or Vendor)
            return q.Read("SELECT Payload FROM Books INDEXED BY BookKind WHERE Company=$0 AND json_extract(Payload,'$.Input.Action') IN ($1,$2) ORDER BY Revision",
                r=>Parse<Entry>(r.GetString(0)),id,(int)Customer,(int)Vendor);
        if(c.Action is not (Journal or Approve or Post or Payment or Credit or Close or Series or Tax or Invoice or Bill) &&
            !(c.Action==Account && !c.Inactive)) return History(q,id);
        var draft=c.Action is Invoice or Bill;
        var doc=c.Action is Payment or Credit?c.Reference:c.Number;
        var party=draft?c.Party:c.Action==Post?q.One("SELECT json_extract(Payload,'$.Party') FROM Books INDEXED BY BookDocument WHERE Company=$0 AND json_extract(Payload,'$.Document')=$1 ORDER BY Revision LIMIT 1",id,doc) as string:null;
        return q.Read("""
            WITH needed AS (
              SELECT Revision FROM Books INDEXED BY BookKind WHERE Company=$0 AND json_extract(Payload,'$.Input.Action') IN ($1,$2,$6,$7)
              UNION SELECT Revision FROM Books INDEXED BY BookNumber WHERE Company=$0 AND json_extract(Payload,'$.Input.Number')=$3
              UNION SELECT Revision FROM Books INDEXED BY BookDocument WHERE Company=$0 AND json_extract(Payload,'$.Document')=$4
              UNION SELECT Revision FROM Books INDEXED BY BookNumber WHERE Company=$0 AND json_extract(Payload,'$.Input.Number')=$5
              UNION SELECT Revision FROM Books INDEXED BY BookParty WHERE Company=$0 AND json_extract(Payload,'$.Party')=$5
            )
            SELECT b.Payload FROM needed n CROSS JOIN Books b ON b.Company=$0 AND b.Revision=n.Revision ORDER BY n.Revision
            """,r=>Parse<Entry>(r.GetString(0)),id,(int)Account,(int)Close,c.Number,doc,party,draft || c.Action==Tax?(int)Tax:-1,draft?(int)Bank:-1);
    }

    static Dictionary<string,decimal> TotalsFor(IEnumerable<Entry> events)
    {
        var net=new Dictionary<string,decimal>();
        foreach(var e in events)
            if(e.Input.Action is not (Invoice or Bill))
                foreach(var leg in e.Legs)
                    net[leg.Account]=net.GetValueOrDefault(leg.Account)+leg.Signed;
        return net;
    }

    // Keep numeric tokens inside JSON. SQLite REAL and SUM cannot preserve decimal precision.
    static Dictionary<string,decimal> Replay(Query q,Guid id)
    {
        var net=new Dictionary<string,decimal>();
        int revision=0;
        q.Scan("""
            SELECT Revision,json_extract(Payload,'$.Input.Action'),Payload -> '$.Legs'
            FROM Books WHERE Company=$0 ORDER BY Revision
            """, r=>{
            if(r.GetInt64(0)!=++revision || r.IsDBNull(1) || r.IsDBNull(2))
                throw new StorageException("Incomplete journal history.");
            if((Work)r.GetInt32(1) is Invoice or Bill) return;
            decimal sum=0;
            foreach(var leg in Parse<Leg[]>(r.GetString(2)) ?? throw new StorageException("Missing journal legs."))
            {
                sum+=leg.Signed;
                net[leg.Account]=net.GetValueOrDefault(leg.Account)+leg.Signed;
            }
            if(sum!=0) throw new StorageException("Unbalanced journal. Preserve the original.");
        },id);
        return net;
    }

    static void ValidateProjections(Microsoft.Data.Sqlite.SqliteConnection db)
    {
        using var tx=db.BeginTransaction(deferred:true);
        var q=new Query(tx);
        if(q.One("""
            SELECT 1 FROM (SELECT Company FROM Totals UNION SELECT Company FROM Projected) p
            LEFT JOIN Companies c ON c.Id=p.Company WHERE c.Id IS NULL LIMIT 1
            """)!=null) throw new StorageException("Unknown projection owner.");
        foreach(var id in q.Read("SELECT Id FROM Companies",r=>r.GetGuid(0)))
        {
            var issues=new List<string>();
            CompareProjection(q,id,Head(q,id),Replay(q,id),issues);
            if(issues.Count!=0)
                throw new StorageException("Projection mismatch. Rebuild totals on a working copy and verify before restoring.");
        }
    }

    static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;

    static void Project(Query q,Guid id,int revision,Entry? added)
    {
        bool reset=added==null || Convert.ToInt64(q.One("SELECT Revision FROM Projected WHERE Company=$0",id))!=revision;
        if(reset) q.Write("DELETE FROM Totals WHERE Company=$0",id);
        foreach(var (key,delta) in (reset?Replay(q,id):TotalsFor([added!])))
        {
            var amount=decimal.Parse(q.One("SELECT Amount FROM Totals WHERE Company=$0 AND Account=$1",id,key) as string??"0",Invariant);
            q.Write("INSERT OR REPLACE INTO Totals VALUES($0,$1,$2)",id,key,(amount+delta).ToString(Invariant));
        }
        q.Write("INSERT OR REPLACE INTO Projected VALUES($0,$1)",id,Head(q,id));
    }

    public Task Rebuild(Guid id)=>Atomic(q=>{
        GuardBooks(q,id);
        Guard(q,id,"company.manage");
        Project(q,id,0,null);
        return true;
    });

    static void CompareProjection(Query q,Guid id,int revision,Dictionary<string,decimal> net,List<string> issues)
    {
        if(revision!=Head(q,id) || revision!=Convert.ToInt64(q.One("SELECT Revision FROM Projected WHERE Company=$0",id)))
            issues.Add("Revision mismatch");
        var stored=q.Read("SELECT Account,Amount FROM Totals WHERE Company=$0",r=>(r.GetString(0),r.GetString(1)),id)
            .ToDictionary(x=>x.Item1,x=>x.Item2);
        foreach(var key in net.Keys.Union(stored.Keys))
            if(!net.ContainsKey(key) || !decimal.TryParse(stored.GetValueOrDefault(key),NumberStyles.Number,Invariant,out var amount) || amount!=net[key])
                issues.Add("Balance "+key);
    }

    public Task<string[]> Diagnose(Guid id)=>Atomic(q=>{
        GuardBooks(q,id);
        var h=History(q,id);
        var issues=new List<string>();
        var net=new Dictionary<string,decimal>();
        var closed=default(DateOnly);
        var reversed=new HashSet<string>();
        var origins=new Dictionary<string,Entry>();
        foreach(var e in h)
        {
            var c=e.Input;
            if(c.Action==Close) closed=c.Date;
            if(c.Action is Invoice or Bill || e.Legs.Length==0) continue;
            if(c.Date<=closed || e.Legs.Sum(l=>l.Signed)!=0 || !origins.TryAdd(c.Number,e)) issues.Add("Posting "+c.Number);
            foreach(var leg in e.Legs) net[leg.Account]=net.GetValueOrDefault(leg.Account)+leg.Signed;
            if(c.Action==Reverse && (!reversed.Add(c.Reference) || !origins.TryGetValue(c.Reference,out var src)
                || !src.Legs.Select(l=>l with { Signed=-l.Signed }).SequenceEqual(e.Legs) || e.DueChange!=-src.DueChange))
                issues.Add("Reversal "+c.Number);
        }
        CompareProjection(q,id,h.Length,net,issues);
        var b=new Books("",h);
        Figure[] Rows(Statement s)=>b.Report(s,default,DateOnly.MaxValue);
        foreach(var row in Rows(Statement.TrialBalance).Where(x=>x.Code!=""))
            if(row.Balance!=net.GetValueOrDefault(row.Code)) issues.Add("Trial "+row.Code);
        var bs=Rows(Statement.BalanceSheet);
        if(bs[^1].Balance!=bs[^2].Balance) issues.Add("Balance sheet");
        if(Rows(Statement.ProfitAndLoss)[^1].Balance!=-b.Masters(Account).Where(x=>x.Class is "Income" or "Expense").Sum(x=>net.GetValueOrDefault(x.Number)))
            issues.Add("Profit");
        var activity=h.ToLookup(x=>x.Document);
        var controls=new Dictionary<string,decimal>();
        var parties=new Dictionary<string,decimal>();
        foreach(var draft in h.Where(x=>x.Input.Action is Invoice or Bill))
        {
            decimal due=0;
            foreach(var line in activity[draft.Document])
            {
                if(line.Input.Action==Reverse) continue;
                if(reversed.Contains(line.Input.Number)) continue;
                if(line.Input.Action==Post) due+=draft.Total;
                if(line.Input.Action is Payment or Credit) due-=line.Input.Amount;
            }
            if(due<0 || due!=activity[draft.Document].Sum(x=>x.DueChange)) issues.Add("Allocation "+draft.Document);
            var account=draft.Input.Account;
            controls[account]=controls.GetValueOrDefault(account)+(draft.Input.Action==Invoice?due:-due);
            parties[draft.Party]=parties.GetValueOrDefault(draft.Party)+due;
        }
        foreach(var (key,value) in controls) if(net.GetValueOrDefault(key)!=value) issues.Add("Control "+key);
        foreach(var row in Rows(Statement.CustomerBalances).Concat(Rows(Statement.VendorBalances)).Where(x=>x.Code!=""))
            if(row.Balance!=parties.GetValueOrDefault(row.Code)) issues.Add("Party "+row.Code);
        return issues.ToArray();
    });
}
