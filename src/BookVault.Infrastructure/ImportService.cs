using BookVault.Application;
using System.Text.Json;
using System.Security.Cryptography;
using static BookVault.Infrastructure.Input;

namespace BookVault.Infrastructure;

internal sealed partial class LocalDatabase : IImports
{
    readonly IAdapter[] Readers = adapters?.ToArray() ?? [new Tables(), new Iif(), new BankFeed()];
    static string Json<T>(T item) => JsonSerializer.Serialize(item);
    static T Parse<T>(string text) => JsonSerializer.Deserialize<T>(text)!;
    Ticket Authorize(Query q, Guid company) => Guard(q, company, "imports.manage");
    public Task Save(Guid company, string name, Mapping mapping) => Atomic(q =>
    {
        Authorize(q, company);
        ValidateName(name);
        Input.Require(Json(mapping).Length <= 16384, "Profile size limit.");
        q.Write("INSERT INTO Profiles VALUES($0,$1,$2) ON CONFLICT(Company,Name) DO UPDATE SET Mapping=excluded.Mapping",
            company, name, Json(mapping));
        return true;
    });
    public Task<Dictionary<string, Mapping>> Profiles(Guid company) => Atomic(q =>
    {
        Authorize(q, company);
        return q.Read("SELECT Name,Mapping FROM Profiles WHERE Company=$0", r => (r.GetString(0), Parse<Mapping>(r.GetString(1))), company)
            .ToDictionary(x => x.Item1, x => x.Item2);
    });
    public Task<Receipt[]> History(Guid company) => Atomic(q =>
    {
        Authorize(q, company);
        return q.Read("SELECT Receipt FROM Imports WHERE Company=$0 ORDER BY rowid DESC", r => Parse<Receipt>(r.GetString(0)), company);
    });
    static HistoricalRow[] ReadRows(Query q, Guid company, Guid session) =>
        q.Read("SELECT Payload FROM Historical WHERE Company=$0 AND Session=$1 ORDER BY Position",
            r => Parse<HistoricalRow>(r.GetString(0)), company, session);
    public Task<HistoricalRow[]> Records(Guid company, Guid session) => Atomic(q =>
    {
        Authorize(q, company);
        return ReadRows(q, company, session);
    });
    Batch Load(string ext, byte[] bytes, Mapping m, CancellationToken token)
    {
        var reader = Readers.SingleOrDefault(a => a.Handles(ext)) ?? throw new InvalidDataException("Unsupported file format.");
        Input.Require(m.Header is >= 1 and <= 100 && Json(m).Length <= 16384 && m.DateFormat.Length <= 32, "Check mapping limits.");
        Input.Require((ext == ".xlsx") == bytes.AsSpan().StartsWith("PK"u8), "File signature mismatch.");
        try { return reader.Parse(bytes, m, token); }
        catch (Exception e) when (e is not (OperationCanceledException or InvalidDataException or OutOfMemoryException))
        {
            throw new InvalidDataException("Check structure, encoding, worksheet and required fields.");
        }
    }
    Preview Stage(Query q, Guid company, string path, Mapping m, CancellationToken token)
    {
        var actor = Authorize(q, company);
        token.ThrowIfCancellationRequested();
        Input.Require(Path.IsPathFullyQualified(path) && !path.StartsWith(@"\\") && !path.StartsWith("//") &&
            !path[2..].Contains(':') && new DriveInfo(Path.GetPathRoot(path)!).DriveType == DriveType.Fixed, "Choose a local file.");
        var info = new FileInfo(path);
        for (var dir = info.Directory; dir != null; dir = dir.Parent) Input.Require(dir.LinkTarget == null, "Linked folder.");
        Input.Require(info.LinkTarget == null && info.Length is > 0 and <= 8000000, "File must be local and 1–8,000,000 bytes.");
        using var stream = info.Open(FileMode.Open, FileAccess.Read, FileShare.Read);
        Input.Require(stream.Length == info.Length, "File changed.");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        var ext = info.Extension.ToLowerInvariant();
        var batch = Load(ext, bytes, m, token);
        Dictionary<string, HistoricalRow> seen = [];
        HashSet<string> signatures = [];
        List<HistoricalRow> rows = [];
        long budget = 0;
        foreach (var raw in batch.Rows)
        {
            token.ThrowIfCancellationRequested();
            var row = NormalizeRows.Map(raw, m);
            Input.Require((budget += Json(row).Length) < 32000000, "Preview exceeds memory limit. Split the source.");
            if (row.Status == "Ready")
            {
                var previous = seen.GetValueOrDefault(row.Key);
                if (previous == null && q.One("SELECT Payload FROM Historical WHERE Company=$0 AND IdentityKey=$1", company, row.Key) is string payload)
                    previous = Parse<HistoricalRow>(payload);
                if (previous != null)
                    row = row with { Status = Json(previous.Fields) == Json(row.Fields) && Json(previous.Original) == Json(row.Original) ? "Exact" : "Conflict" };
                else if (!signatures.Add(row.Signature) || q.One("SELECT 1 FROM Historical WHERE Company=$0 AND Signature=$1", company, row.Signature) != null)
                    row = row with { Status = "Probable" };
                seen.TryAdd(row.Key, row);
            }
            rows.Add(row);
        }
        var all = rows.ToArray();
        var checks = Reconcile.Check(all);
        if (Authorize(q, company).User != actor.User) throw Denied();
        return new(company, actor.User, info.Name, Convert.ToHexString(SHA256.HashData(bytes)), ext, m, batch.Sheets, all, checks);
    }
    public Task<Preview> Inspect(Guid company, string path, Mapping mapping, CancellationToken token = default) =>
        Atomic(q => Stage(q, company, path, Parse<Mapping>(Json(mapping)), token));
    public async Task<Guid> Confirm(string path, Preview preview, bool acceptRepeated, IProgress<int>? progress = null, CancellationToken token = default)
    {
        var result = await Atomic(q =>
        {
            var company = preview.Company;
            var p = Stage(q, company, path, Parse<Mapping>(Json(preview.Profile)), token);
            Input.Require(p.Ready && Json(p) == Json(preview), "Blocked or changed. Preview again.");
            Input.Require(acceptRepeated || p.Rows.All(r => r.Status != "Probable"), "Review repeated transactions.");
            var id = Guid.NewGuid();
            var receipt = new Receipt(id, DateTime.UtcNow, p.Summary.Replace("Review before confirming", "Validated"), "Committed", Json(p.Checks), p.User, p.Hash, Json(p.Profile));
            q.Write("INSERT INTO Imports VALUES($0,$1,$2,$3,$4,$5,$6)", company, id, p.User, p.Hash, p.Format, Json(p.Profile), Json(receipt));
            q.Write("SAVEPOINT records");
            try
            {
                progress?.Report(0);
                int last = 0;
                for (int i = 0; i < p.Rows.Length; i++)
                {
                    token.ThrowIfCancellationRequested();
                    var row = p.Rows[i];
                    q.Write("INSERT INTO Historical VALUES($0,$1,$2,$3,$4,$5)", company, id, i, row.Key, row.Signature, Json(row));
                    int percent = (i + 1) * 100 / p.Rows.Length;
                    if (last != percent) progress?.Report(last = percent);
                }
                var stored = ReadRows(q, company, id);
                Input.Require(stored.Length == p.Rows.Length && stored.Zip(p.Rows).All(pair => Json(pair.First) == Json(pair.Second)) &&
                    Json(Reconcile.Check(stored)) == receipt.Report, "Readback failed.");
                if (Authorize(q, company).User != p.User) throw Denied();
                token.ThrowIfCancellationRequested();
                q.Write("RELEASE records");
                return (Id: id, Error: (Exception?)null);
            }
            catch (Exception failure) when (failure is OperationCanceledException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException)
            {
                q.Write("ROLLBACK TO records");
                q.Write("RELEASE records");
                if (Authorize(q, company).User != p.User) throw Denied();
                var failed = receipt with
                {
                    Status = failure is OperationCanceledException ? "Cancelled" : "Rolled back",
                    Summary = p.Summary + " · 0 written",
                    Report = "[]"
                };
                q.Write("UPDATE Imports SET Receipt=$2 WHERE Company=$0 AND Session=$1", company, id, Json(failed));
                return (Id: id, Error: (Exception?)failure);
            }
        });
        if (result.Error is OperationCanceledException) throw new OperationCanceledException(token);
        if (result.Error != null) throw new InvalidDataException("Import rolled back. Check history.");
        return result.Id;
    }
}
