using System.Globalization;
using static BookVault.Application.Work;
namespace BookVault.Application;

public static class Clearing
{
    public static BankRow[] ParseRows(string csv)
    {
        using var reader=new StringReader(csv.TrimStart('\uFEFF'));
        if(reader.ReadLine()!="id,date,amount") throw new FormatException("Expected id,date,amount");
        var rows=new List<BankRow>();
        while(reader.ReadLine() is string line)
        {
            var fields=line.Split(',').Select(v=>v.Trim()).Select(v=>
                v.StartsWith('"') && v.EndsWith('"') && v.Length>=2?v[1..^1]:v).ToArray();
            if(fields.Length!=3 || fields.Any(v=>v.Contains('"')) ||
                !DateOnly.TryParseExact(fields[1],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date) ||
                fields[2].Length>24 || !decimal.TryParse(fields[2],NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var amount))
                throw new FormatException($"Check CSV row {rows.Count+2}.");
            rows.Add(new(fields[0],date,amount));
        }
        return rows.ToArray();
    }

    public static Figure[] Outstanding(IEnumerable<Entry> history)
    {
        var h=history.ToArray();
        var undone=h.Where(e=>e.Input.Action==UndoMatch).Select(e=>e.Input.Reference).ToHashSet();
        var matches=h.Where(e=>e.Input.Action==MatchBank && !undone.Contains(e.Input.Number)).Select(e=>e.Input).ToArray();
        var lines=matches.ToLookup(c=>(c.Reference,c.Parent));
        var journal=matches.ToLookup(c=>(c.Account,c.Offset));
        var accounts=h.Where(e=>e.Input.Action==Bank).Select(e=>e.Input.Account).ToHashSet();
        var result=new List<Figure>();
        foreach(var e in h)
        {
            var c=e.Input;
            if(c.Action==ImportBank)
                foreach(var row in c.Rows!)
                    result.Add(new(c.Account,"Statement "+row.Id,Balance:row.Amount-lines[(c.Number,row.Id)].Sum(x=>x.Amount),Source:c.Number,Date:row.Date,Document:row.Id));
            if(c.Action is Invoice or Bill) continue;
            foreach(var group in e.Legs.Where(l=>accounts.Contains(l.Account)).GroupBy(l=>l.Account))
                result.Add(new(group.Key,"Ledger",Balance:group.Sum(l=>l.Signed)-journal[(group.Key,c.Number)].Sum(x=>x.Amount),Source:c.Number,Date:c.Date));
        }
        return result.Where(r=>r.Balance!=0).ToArray();
    }
}
