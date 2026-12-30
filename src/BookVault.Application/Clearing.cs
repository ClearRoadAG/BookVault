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

    // Replacement imports may carry an earlier bank cutoff than the correction date.
    public static IEnumerable<Entry> AsOf(IEnumerable<Entry> history,DateOnly to)
    {
        var deferred=new HashSet<string>();
        foreach(var e in history)
        {
            var c=e.Input;
            if(c.Action==VoidStatement && c.Date>to) deferred.Add(c.Account);
            if(c.Date>to) continue;
            if(c.Action is ImportBank or MatchBank or CompleteBank or UndoMatch or VoidStatement && deferred.Contains(c.Account)) continue;
            yield return e;
        }
    }

    public static Entry[] ActiveStatements(Entry[] history)
    {
        var removed=history.Where(e=>e.Input.Action==VoidStatement).Select(e=>e.Input.Reference).ToHashSet();
        return history.Where(e=>e.Input.Action==ImportBank && !removed.Contains(e.Input.Number)).ToArray();
    }

    public static Figure[] Outstanding(IEnumerable<Entry> history)
    {
        var h=history.ToArray();
        var active=ActiveStatements(h).Select(e=>e.Input.Number).ToHashSet();
        var undone=h.Where(e=>e.Input.Action==UndoMatch).Select(e=>e.Input.Reference).ToHashSet();
        var matches=h.Where(e=>e.Input.Action==MatchBank && active.Contains(e.Input.Reference) && !undone.Contains(e.Input.Number)).Select(e=>e.Input).ToArray();
        var lines=matches.ToLookup(c=>(c.Reference,c.Parent));
        var journal=matches.ToLookup(c=>(c.Account,c.Offset));
        var accounts=h.Where(e=>e.Input.Action==Bank).Select(e=>e.Input.Account).ToHashSet();
        var result=new List<Figure>();
        foreach(var e in h)
        {
            var c=e.Input;
            if(c.Action==ImportBank && active.Contains(c.Number))
                foreach(var row in c.Rows!)
                    result.Add(new(c.Account,"Statement "+row.Id,Balance:row.Amount-lines[(c.Number,row.Id)].Sum(x=>x.Amount),Source:c.Number,Date:row.Date,Document:row.Id));
            if(c.Action is Invoice or Bill) continue;
            foreach(var group in e.Legs.Where(l=>accounts.Contains(l.Account)).GroupBy(l=>l.Account))
                result.Add(new(group.Key,"Ledger",Balance:group.Sum(l=>l.Signed)-journal[(group.Key,c.Number)].Sum(x=>x.Amount),Source:c.Number,Date:c.Date));
        }
        return result.Where(r=>r.Balance!=0).ToArray();
    }
}
