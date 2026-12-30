namespace BookVault.Application;

public enum Kind
{
    Company, Account, AccountType, Customer, Vendor, Employee, Item, Class, Journal,
    JournalLine, Invoice, InvoiceLine, Payment, Bill, Expense, Bank, TaxCode, Currency, Opening,
    Check, Transfer, Split, Balance, Unsupported
}

public record Mapping(string Sheet = "", string Type = "", string Currency = "", string DateFormat = "yyyy-MM-dd",
    string Separator = ".", string Encoding = "utf-8", Dictionary<string, string>? Columns = null, int Header = 1);
public record HistoricalRow(string Origin, Dictionary<string, string> Original, Dictionary<string, string> Fields,
    string Key, string Signature, string Status, string Notes)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string Detail => string.Join(" | ", Fields.Select(x => $"{x.Key}={x.Value}"));
    [System.Text.Json.Serialization.JsonIgnore]
    public string Source => string.Join(" | ", Original.Select(x => $"{x.Key}={x.Value}"));
}
public record CheckResult(string Test, string Records, string Source, string Imported, string Difference, string Status, string Explanation);
public record Preview(Guid Company, Guid User, string File, string Hash, string Format, Mapping Profile,
    string[] Sheets, HistoricalRow[] Rows, CheckResult[] Checks)
{
    public bool Ready => Rows.Length > 0 && Rows.All(r => r.Status is "Ready" or "Probable") && Checks.All(c => c.Status != "Failed");
    public string Summary => $"{File} · {Format} · {Rows.Length} rows · " +
        string.Join(", ", Rows.GroupBy(r => r.Status).Select(g => $"{g.Key} {g.Count()}")) +
        $" · warnings {Rows.Count(r => r.Notes.Length > 0)} · {(Ready ? "Review before confirming" : "Blocked")}";
}
public record Receipt(Guid Id, DateTime Utc, string Summary, string Status, string Report, Guid Actor, string FileHash, string Profile)
{
    public string Reconciliation => Status != "Committed" ? "No records" :
        Report.Contains("Not verifiable", StringComparison.Ordinal) ? "Matched with unavailable controls" : "Passed";
}
public interface IImports
{
    Task<Preview> Inspect(Guid company, string path, Mapping mapping, CancellationToken token = default);
    Task<Guid> Confirm(string path, Preview preview, bool acceptRepeated, IProgress<int>? progress = null, CancellationToken token = default);
    Task<Receipt[]> History(Guid company);
    Task Save(Guid company, string name, Mapping mapping);
    Task<Dictionary<string, Mapping>> Profiles(Guid company);
    Task<HistoricalRow[]> Records(Guid company, Guid session);
}
