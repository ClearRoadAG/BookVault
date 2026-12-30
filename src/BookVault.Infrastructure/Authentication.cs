using BookVault.Application;
using BookVault.Domain;
using Microsoft.Data.Sqlite;

namespace BookVault.Infrastructure;

internal sealed class Query(SqliteTransaction transaction)
{
    private SqliteCommand Command(string sql, object?[] args)
    {
        var cmd = transaction.Connection!.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        for (int i = 0; i < args.Length; i++) cmd.Parameters.AddWithValue("$" + i, args[i] ?? DBNull.Value);
        return cmd;
    }
    public T[] Read<T>(string sql, Func<SqliteDataReader, T> project, params object?[] args)
    {
        using var cmd = Command(sql, args);
        using var reader = cmd.ExecuteReader();
        List<T> rows = [];
        while (reader.Read()) rows.Add(project(reader));
        return rows.ToArray();
    }
    public void Scan(string sql, Action<SqliteDataReader> visit, params object?[] args)
    {
        using var cmd = Command(sql, args);
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) visit(reader);
    }

    public object? One(string sql, params object?[] args)
    {
        using var cmd = Command(sql, args);
        return cmd.ExecuteScalar();
    }
    public void Write(string sql, params object?[] args)
    {
        using var cmd = Command(sql, args);
        cmd.ExecuteNonQuery();
    }
}

internal sealed partial class LocalDatabase : IAuthentication, IAccounts, IAccess
{
    private readonly IPasswords passwords = hasher ?? new Passwords();
    private long Now => (clock ?? TimeProvider.System).GetUtcNow().ToUnixTimeSeconds();
    private sealed record Ticket(Guid User, Guid Company, string Stamp, long Started, long Used);
    private Ticket? ticket;
    private void Audit(Query q, string action, Guid? subject = null, Guid? company = null, Guid? role = null) =>
        q.Write("INSERT INTO SecurityEvents(At,Event,Actor,Company,Subject,Role) VALUES($0,$1,$2,$3,$4,$5)",
            Now, action, ticket?.User, company, subject, role);

    private Task<T> Atomic<T>(Func<Query, T> operation, bool endSession = false) => Run(() =>
    {
        using var db = OpenLive();
        using var tx = db.BeginTransaction();
        ValidateSchema(db, true, tx);
        var value = operation(new(tx));
        try { tx.Commit(); } catch { ticket = null; throw; }
        return value;
    }, endSession: endSession);
    private static string Normalize(string login) => login.Trim().Normalize(System.Text.NormalizationForm.FormKC).ToUpperInvariant();
    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || name.Any(char.IsControl))
            throw new ArgumentException("Enter a name of 1–100 printable characters.");
    }
    private Guid Insert(Query q, string login, string display, string? email, string password, Guid? company)
    {
        login = Normalize(login);
        ValidateName(login);
        ValidateName(display);
        if (q.One("SELECT 1 FROM Users WHERE Login=$0", login) != null)
            throw new ArgumentException("Username unavailable.");
        var id = Guid.NewGuid();
        q.Write("""
            INSERT INTO Users(Id,Login,Display,Email,Digest,Created,Modified,Changed,Stamp)
            VALUES($0,$1,$2,$3,$4,$5,$5,$5,$6)
            """, id, login, display, email, passwords.Hash(password), Now, Guid.NewGuid());
        Audit(q, "account.created", id, company);
        return id;
    }
    public Task<bool> NeedsSetup() => Atomic(q => q.One("SELECT 1 FROM Setup") == null);
    public Task Setup(string login, string display, string password, CompanyProfile? initial) => Atomic(q =>
    {
        if (q.One("SELECT 1 FROM Setup") != null || q.One("SELECT 1 FROM Users") != null) throw Denied();
        var id = Insert(q, login, display, null, password, null);
        q.Write("INSERT INTO Setup VALUES(1,$0)", id);
        Audit(q, "initialized", id);
        foreach (var c in q.Read("SELECT Id FROM Companies", r => r.GetGuid(0))) Seed(q, c, id);
        if (initial != null)
        {
            initial.Validate();
            var company = Guid.NewGuid();
            q.Write("INSERT INTO Companies VALUES($0,$1,$1,1,$2,$3,$4,$5,$6,$7,$8,$9,$10)",
                company, DateTime.UtcNow, initial.Name, initial.LegalName, initial.Country, initial.Currency,
                initial.Precision, initial.TimeZone, initial.FiscalMonth, initial.FiscalDay, initial.Active);
            Seed(q, company, id);
        }
        return true;
    });

    private const string Dummy = "$argon2id$v=19$m=65536,t=3,p=1$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";
    public async Task<bool> Login(string login, string password)
    {
        // Gate prevents use before commit. Commit failure clears the ticket.
        return await Atomic(q =>
        {
            ticket = null;
            var u = q.Read("SELECT Id,Digest,Enabled,Stamp,Retry FROM Users WHERE Login=$0",
                r => new { Id = r.GetGuid(0), Hash = r.GetString(1), Enabled = r.GetBoolean(2), Stamp = r.GetString(3), Retry = r.GetInt64(4) },
                Normalize(login)).SingleOrDefault();
            bool ok = passwords.Verify(password, u?.Hash ?? Dummy, out bool upgrade);
            if (u == null || !ok || !u.Enabled || u.Retry > Now)
            {
                if (u != null && u.Retry <= Now && u.Enabled)
                    q.Write("UPDATE Users SET Retry=$0+CASE WHEN Failures<4 THEN 0 ELSE min(60,1<<min(6,Failures-3)) END, Failures=min(10,Failures+1) WHERE Id=$1", Now, u.Id);
                Audit(q, "login.failed", u?.Id);
                return false;
            }
            q.Write("UPDATE Users SET LastLogin=$0,Failures=0,Retry=0,Digest=$1 WHERE Id=$2", Now,
                upgrade ? passwords.Hash(password) : u.Hash, u.Id);
            var company = Choices(q, u.Id).FirstOrDefault()?.Id ?? Guid.Empty;
            Audit(q, "login.success", u.Id, company == Guid.Empty ? null : company);
            ticket = new(u.Id, company, u.Stamp, Now, Now);
            return true;
        });
    }
    private static InvalidOperationException Denied() => new("Access denied. Check your session and company.");
    private Ticket? Valid(Query q)
    {
        if (ticket is not { } t) return null;
        if (Now < t.Used || Now - t.Used >= 900 || Now - t.Started >= 28800 ||
            q.One("SELECT 1 FROM Users WHERE Id=$0 AND Enabled=1 AND Stamp=$1", t.User, t.Stamp) == null)
        {
            Audit(q, "session.invalid", t.User);
            return ticket = null;
        }
        return t;
    }
    private Ticket Require(Query q) => Valid(q) ?? throw Denied();
    public Task Logout() => Atomic(q =>
    {
        var t = ticket;
        try { if (t != null) Audit(q, "logout", t.User, t.Company == Guid.Empty ? null : t.Company); }
        finally { ticket = null; }
        return true;
    }, endSession: true);
    public Task<Session?> Current(bool activity = false) => Atomic<Session?>(q =>
    {
        if (Valid(q) is not { } t) return null;
        var choices = Choices(q, t.User);
        if (!choices.Any(c => c.Id == t.Company)) t = t with { Company = Guid.Empty };
        ticket = activity ? t with { Used = Now } : t;
        return new(t.User, (string)q.One("SELECT Display FROM Users WHERE Id=$0", t.User)!,
            t.Company, choices, Rights(q, t), Owner(q, t.User));
    });
    private void Replace(Query q, Guid user, string password, string action, Guid? company)
    {
        var old = (string)q.One("SELECT Digest FROM Users WHERE Id=$0", user)!;
        if (passwords.Verify(password, old, out _)) throw new ArgumentException("Choose a different password.");
        q.Write("UPDATE Users SET Digest=$0,Stamp=$1,Modified=$2,Changed=$2,Failures=0,Retry=0 WHERE Id=$3",
            passwords.Hash(password), Guid.NewGuid(), Now, user);
        Audit(q, action, user, company);
    }
    public async Task ChangePassword(string oldPassword, string password)
    {
        var accepted = await Atomic(q =>
        {
            var t = Require(q);
            if (q.One("SELECT 1 FROM Users WHERE Id=$0 AND Retry>$1", t.User, Now) != null) return false;
            if (!passwords.Verify(oldPassword, (string)q.One("SELECT Digest FROM Users WHERE Id=$0", t.User)!, out _))
            {
                q.Write("UPDATE Users SET Retry=$0+min(60,1<<min(6,Failures)),Failures=min(10,Failures+1) WHERE Id=$1", Now, t.User);
                Audit(q, "password.rejected", t.User);
                return false;
            }
            Replace(q, t.User, password, "password.changed", null);
            ticket = null;
            return true;
        });
        if (!accepted) throw new ArgumentException("Check your current password or try again later.");
    }
}
