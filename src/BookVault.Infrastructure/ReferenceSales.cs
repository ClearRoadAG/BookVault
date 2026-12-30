using BookVault.Application;
using BookVault.Domain;
using static BookVault.Application.SalesStep;

namespace BookVault.Infrastructure;

internal sealed partial class LocalDatabase : IReferenceSales
{
    public Task<SalesSnapshot> Sales(Guid company, string run, int revision, SalesRequest request) => Atomic(q =>
    {
        var actor = Guard(q, company, "transactions.view");
        var step = request.Step;
        if (step is SalesStep.Open or Reverse or Close) Guard(q, company, "company.manage");
        else if (step != Read) Guard(q, company, "transactions.create");

        static bool Key(string s) => s.Length is > 0 and <= 40 &&
            s.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
        static void Check(bool ok, string message)
        {
            if (!ok) throw new ArgumentException(message);
        }
        Check(Key(run), "Use a run ID of 1–40 letters, digits, hyphens or underscores.");
        var profile = q.Read("SELECT Profile_Currency,Profile_Precision FROM Companies WHERE Id=$0",
            r => (Currency:r.GetString(0), Scale:r.GetInt32(1)), company).Single();
        var events = q.Read("SELECT Payload FROM ReferenceEvents WHERE Company=$0 AND Run=$1 ORDER BY Revision",
            r => Parse<SalesEntry>(r.GetString(0)), company, run).ToList();
        SalesEntry? Find(SalesStep kind) => events.LastOrDefault(e => e.Request.Step == kind);
        Dictionary<string,decimal> ActiveReceipts()
        {
            var undone = events.Where(e => e.Request.Step == Reverse).Select(e => e.Request.Reference).ToHashSet();
            return events.Where(e => e.Request.Step == Receive && !undone.Contains(e.Request.Reference))
                .ToDictionary(e => e.Request.Reference, e => e.Request.Amount);
        }
        var setup = Find(SalesStep.Open)?.Request.Detail ?? (step == SalesStep.Open ? request.Detail : "");
        var accounts = (setup == "" ? "Bank,AR,Revenue" : setup).Split(',', StringSplitOptions.TrimEntries);
        Check(accounts.Length == 3 && accounts.All(Key) && accounts.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 3,
            "Use three distinct account IDs in bank, receivables, revenue order.");
        var (bank, ar, revenue) = (accounts[0], accounts[1], accounts[2]);
        SalesSnapshot Snapshot()
        {
            decimal Balance(string account) => events.Sum(e => e.Debit == account ? e.Value :
                e.Credit == account ? -e.Value : 0m);
            var issued = Find(Issue) != null;
            var receipts = ActiveReceipts();
            var statement = Find(Match)?.Request;
            var errors = new List<string>();
            int matches = 0;
            decimal? difference = null;
            if (statement != null)
            {
                var lines = new Dictionary<string,decimal>();
                foreach (var line in statement.Detail.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    var pair = line.Split('=');
                    Check(pair.Length == 2 && Key(pair[0]) && lines.TryAdd(pair[0],ReferenceAmount.Parse(pair[1])) && lines[pair[0]] > 0, "Use unique receipt=amount lines separated by commas.");
                    Money.Encode(lines[pair[0]], profile.Scale);
                }
                foreach (var key in lines.Keys.Union(receipts.Keys))
                    if (lines.GetValueOrDefault(key) == receipts.GetValueOrDefault(key)) matches++;
                    else errors.Add("Missing or unequal receipt " + key);
                difference = statement.Amount - Balance(bank);
                if (lines.Values.Sum() != statement.Amount) errors.Add("Lines differ from closing balance.");
                if (difference != 0) errors.Add("Closing balance differs from bank.");
            }
            return new(profile.Currency, issued ? "SIM-" + run : null, Balance(bank), Balance(ar),
                -Balance(revenue), (issued ? Find(Draft)!.Request.Amount : 0) - receipts.Values.Sum(),
                matches, difference, errors.ToArray(), events.ToArray());
        }

        if (step == Read) return Snapshot();
        var previous = events.FirstOrDefault(e => e.Request.Step == step &&
            (step is not (Receive or Reverse or Match) || e.Request.Reference == request.Reference));
        if (previous != null)
        {
            Check(previous.Request == request, "Reference already used with different details.");
            return Snapshot();
        }
        Check(revision == events.Count, "Run changed. Read again before editing.");
        Check(events.Count < 1000 && Find(Close) == null, "Run closed or full.");
        Check(step == SalesStep.Open || Find(SalesStep.Open) != null, "Management must open the run first.");
        Check(request.Detail.Length <= 4096 && request.Reference.Length <= 40, "Input too long.");
        Money.Encode(request.Amount, profile.Scale);
        var current = Snapshot();
        string debit = "", credit = "";
        decimal value = 0;
        switch (step)
        {
            case SalesStep.Open: break;
            case Draft:
                Check(Key(request.Reference) && request.Amount > 0, "Enter synthetic customer ID and positive service amount.");
                break;
            case Issue:
                Check(Find(Draft) != null, "Draft first.");
                (debit,credit,value) = (ar,revenue,Find(Draft)!.Request.Amount);
                break;
            case Receive:
                Check(Find(Match) == null && Key(request.Reference) && request.Amount > 0 &&
                    request.Amount <= current.StatementDue, "Check receipt ID, outstanding amount and reconciliation status.");
                (debit,credit,value) = (bank,ar,request.Amount);
                break;
            case Reverse:
                Check(Find(Match) == null && ActiveReceipts().ContainsKey(request.Reference) &&
                    !string.IsNullOrWhiteSpace(request.Detail), "Supply an active unreconciled receipt ID and reason.");
                (debit,credit,value) = (ar,bank,ActiveReceipts()[request.Reference]);
                break;
            case Match:
                Check(current.Invoice != null && Key(request.Reference) && request.Amount >= 0, "Issue first and enter statement ID and closing balance.");
                break;
            case Close:
                Check(current.Difference == 0 && current.Exceptions.Length == 0, "Resolve reconciliation before close.");
                break;
            default: throw new ArgumentException("Unknown action.");
        }
        var entry = new SalesEntry(request,actor.User,Now,debit,credit,value);
        events.Add(entry);
        var next = Snapshot();
        Check(next.Bank + next.Receivable == next.Revenue && next.StatementDue == next.Receivable, "Control totals disagree.");
        q.Write("INSERT INTO ReferenceEvents VALUES($0,$1,$2,$3,$4,$5)",company,run,next.Revision,actor.User,entry.At,Json(entry));
        return next;
    });
}
