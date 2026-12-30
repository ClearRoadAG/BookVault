namespace BookVault.Application;

public enum Statement { TrialBalance, ProfitAndLoss, BalanceSheet, GeneralLedger, AccountTransactions,
    Receivables, Payables, CustomerBalances, VendorBalances, PartyStatement, History, Chart, Customers, Vendors, Taxes }
public record Figure(string Code,string Description, decimal Opening=0,decimal Debit=0,decimal Credit=0,
    decimal Balance=0,string Source="",DateOnly? Date=null,string Document="");

public static class Reports
{
    public static Figure[] Report(this Books books,Statement report,DateOnly from,DateOnly to,string filter="")
    {
        if(from>to) throw new ArgumentException("Start must precede end.");
        var result=new List<Figure>();
        var h=books.Events.Where(e=>e.Input.Date<=to).ToArray();
        var posted=h.Where(e=>e.Legs.Length>0 && e.Input.Action is not (Work.Invoice or Work.Bill))
            .OrderBy(e=>e.Input.Date).ToArray();
        var ledger=posted.SelectMany(e=>e.Legs.Select(l=>(e,l))).ToLookup(x=>x.l.Account);
        static decimal Dr(decimal x)=>Math.Max(x,0);
        static decimal Cr(decimal x)=>Math.Max(-x,0);
        void Activity(string code,string label,IEnumerable<(Entry e,decimal amount)> items,bool detail)
        {
            var opening=items.Where(x=>x.e.Input.Date<from).Sum(x=>x.amount);
            decimal balance=opening,dr=0,cr=0;
            foreach(var (e,value) in items.Where(x=>x.e.Input.Date>=from))
            {
                var before=balance;
                balance+=value; dr+=Dr(value); cr+=Cr(value);
                if(detail) result.Add(new(code,label+" · "+e.Input.Action,before,Dr(value),Cr(value),balance,e.Input.Number,e.Input.Date,e.Document));
            }
            result.Add(new(code,label,opening,dr,cr,balance));
        }
        if(report==Statement.History)
            return h.Where(e=>e.Input.Date>=from).Reverse().Select(e=>new Figure(e.Input.Number,
                $"{e.Input.Action} {e.Party} {e.Input.Reference}",Balance:e.Total,Source:e.Input.Number,Date:e.Input.Date,Document:e.Document)).ToArray();
        if(report==Statement.Taxes)
        {
            var sales=h.Where(e=>e.Input.Action==Work.Invoice).Select(e=>e.Document).ToHashSet();
            return posted.Where(e=>e.Input.Date>=from).SelectMany(e=>e.Taxes.Select(t=>new Figure(t.Code,
                $"{(sales.Contains(e.Document)?"Output":"Purchase")} · {t.Class} {t.Percent}% · {e.Party}",Balance:t.Value,Source:e.Input.Number,Date:e.Input.Date,Document:e.Document))).ToArray();
        }
        if(report is Statement.Customers or Statement.Vendors or Statement.Receivables or Statement.Payables
            or Statement.CustomerBalances or Statement.VendorBalances or Statement.PartyStatement)
        {
            var vendor=report is Statement.Vendors or Statement.Payables or Statement.VendorBalances;
            var parties=books.Masters(vendor?Work.Vendor:Work.Customer);
            if(report==Statement.PartyStatement) parties=parties.Concat(books.Masters(Work.Vendor)).Where(p=>p.Number==filter);
            var byParty=posted.Where(e=>e.DueChange!=0).ToLookup(e=>e.Party);
            foreach(var p in parties)
            {
                var label=p.Name+(p.Inactive?" (inactive)":"");
                if(report is Statement.Receivables or Statement.Payables)
                {
                    foreach(var g in byParty[p.Number].GroupBy(e=>e.Document))
                    {
                        var due=g.Sum(e=>e.DueChange);
                        if(due!=0) result.Add(new(p.Number,label,Balance:due,Source:g.Key,Date:g.First().Input.Due,Document:g.Key));
                    }
                }
                else Activity(p.Number,label,byParty[p.Number].Select(e=>(e,e.DueChange)),report==Statement.PartyStatement);
            }
            if(report!=Statement.PartyStatement) result.Add(new("","Total due",Balance:result.Sum(r=>r.Balance)));
            return result.ToArray();
        }
        decimal profit=0,assets=0,claims=0;
        foreach(var a in books.Masters(Work.Account).OrderBy(a=>a.Number))
        {
            var label=$"{a.Class} · {a.Name} · {a.Subtype} {a.Parent}"+(a.Inactive?" (inactive)":"");
            var rows=ledger[a.Number];
            var balance=rows.Sum(x=>x.l.Signed);
            bool nominal=a.Class is "Income" or "Expense";
            switch(report)
            {
                case Statement.TrialBalance:
                    result.Add(new(a.Number,label,Debit:Dr(balance),Credit:Cr(balance),Balance:balance));
                    break;
                case Statement.ProfitAndLoss:
                    if(!nominal) continue;
                    var net=rows.Where(x=>x.e.Input.Date>=from).Sum(x=>x.l.Signed);
                    profit-=net;
                    result.Add(new(a.Number,label,Balance:a.Class=="Income"?-net:net));
                    break;
                case Statement.BalanceSheet:
                    if(nominal) { profit-=balance; continue; }
                    if(a.Class=="Asset") assets+=balance; else claims-=balance;
                    result.Add(new(a.Number,label,Balance:a.Class=="Asset"?balance:-balance));
                    break;
                default:
                    if(report==Statement.AccountTransactions && a.Number!=filter) continue;
                    Activity(a.Number,label,rows.Select(x=>(x.e,x.l.Signed)),report!=Statement.Chart);
                    break;
            }
        }
        if(report==Statement.TrialBalance) result.Add(new("","Total",Debit:result.Sum(r=>r.Debit),Credit:result.Sum(r=>r.Credit)));
        if(report==Statement.ProfitAndLoss) result.Add(new("","Net income",Balance:profit));
        if(report==Statement.BalanceSheet)
        {
            result.Add(new("","Accumulated earnings",Balance:profit));
            result.Add(new("","Assets",Balance:assets));
            result.Add(new("","Liabilities and equity",Balance:claims+profit));
        }
        return result.ToArray();
    }
}
