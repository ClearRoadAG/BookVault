using IDatabase = BookVault.Application.IDatabase;
using Microsoft.EntityFrameworkCore.Storage;
using BookVault.Application;
using BookVault.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BookVault.Infrastructure;

public static class Persistence
{
    public static IServiceCollection AddVault(this IServiceCollection services, string folder, string? backups = null)
    {
        return services.AddSingleton<IAdapter,Tables>().AddSingleton<IAdapter,Iif>().AddSingleton<IAdapter,BankFeed>()
            .AddSingleton<IPasswords, Passwords>().AddSingleton(s => new LocalDatabase(Path.Combine(folder, "Data", "Vault.db"),
                backups ?? Path.Combine(folder, "Backups"), s.GetRequiredService<IPasswords>(), adapters:s.GetServices<IAdapter>()))
            .AddSingleton<IAuthentication>(s => s.GetRequiredService<LocalDatabase>())
            .AddSingleton<IAccess>(s => s.GetRequiredService<LocalDatabase>())
            .AddSingleton<IAccounts>(s => s.GetRequiredService<LocalDatabase>())
            .AddSingleton<IDatabase>(s => s.GetRequiredService<LocalDatabase>())
            .AddSingleton<IReferenceSales>(s => s.GetRequiredService<LocalDatabase>()).AddSingleton<IImports>(s => s.GetRequiredService<LocalDatabase>()).AddSingleton<ICompanies>(s => s.GetRequiredService<LocalDatabase>());
    }
}

internal sealed partial class LocalDatabase(string path, string backups, IPasswords? hasher = null, TimeProvider? clock = null, IEnumerable<IAdapter>? adapters=null) : IDatabase, ICompanies
{
    private readonly SemaphoreSlim gate = new(1);
    private bool ready;
    private string? installation;

    private SqliteConnection OpenLive()
    {
        var db = Open(path);
        try
        {
            ValidateSchema(db, true);
            if (Scalar(db, "SELECT IdentityKey FROM Installation WHERE Id=1") as string != installation ||
                Scalar(db, "SELECT max(MigrationId) FROM __EFMigrationsHistory") as string != ReferenceMigration.Id)
                throw new StorageException("Database changed. Restart BookVault.");
            return db;
        }
        catch { db.Dispose(); throw; }
    }

    private async Task<T> Run<T>(Func<T> work, bool requireReady = true, CancellationToken token = default, bool endSession = false)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\"))
                    throw new StorageException("Select an absolute local database path.");
                if (requireReady && !ready) throw new StorageException("Database unavailable.");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var lease = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
                return work();
            }, token).ConfigureAwait(false);
        }
        catch (SqliteException e) when (e.SqliteErrorCode is 11 or 26)
        {
            throw new StorageException("Database damaged or unreadable. Preserve it for recovery.", e);
        }
        catch (Exception e) when (e is SqliteException or DbUpdateException or IOException
            or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            throw new StorageException("Storage operation failed. Check file access, space and integrity.", e);
        }
        finally { if (endSession) ticket = null; gate.Release(); }
    }

    internal static SqliteConnection Open(string file, SqliteOpenMode mode = SqliteOpenMode.ReadWrite)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = file,
            Mode = mode,
            Pooling = false,
            ForeignKeys = true,
            DefaultTimeout = 3
        }.ToString());
        try
        {
            connection.Open();
            Scalar(connection, "PRAGMA trusted_schema=OFF");
            if (mode != SqliteOpenMode.ReadOnly) Scalar(connection, "PRAGMA synchronous=FULL");
            return connection;
        }
        catch { connection.Dispose(); throw; }
    }

    internal static VaultContext Context(SqliteConnection connection, Guid owner = default) =>
        new(new DbContextOptionsBuilder<VaultContext>().UseSqlite(connection).Options, owner);

    internal static object? Scalar(SqliteConnection connection, string sql)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }

    private static string[] Rows(SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = transaction;
        using var reader = cmd.ExecuteReader();
        List<string> values = [];
        while (reader.Read()) values.Add(reader.GetString(0));
        return values.ToArray();
    }

    private static DatabaseHealth Inspect(SqliteConnection connection, bool latest = true)
    {
        var version = ValidateSchema(connection, latest);
        if (Scalar(connection, "PRAGMA integrity_check") is not "ok" ||
            Scalar(connection, "PRAGMA foreign_key_check") != null ||
            Scalar(connection, "SELECT IdentityKey FROM Installation WHERE Id=1 AND Product='BookVault'") is not string key)
            throw new StorageException("Database integrity check failed.");
        using var db = Context(connection);
        ValidateContent(connection, version);
        _ = db.Set<CompanyRow>().IgnoreQueryFilters().Take(1).ToList();
        return new(key, version, Convert.ToInt32(Scalar(connection, "SELECT count(*) FROM Companies")));
    }

    public Task<DatabaseHealth> InitializeAsync() => Run(() =>
    {
        ticket = null; ready = false;
        bool exists = File.Exists(path);
        string target = exists ? path : path + "." + Guid.NewGuid() + ".tmp";
        using (var connection = Open(target, exists ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadWriteCreate))
        {
            using var db = Context(connection);
            if (!exists || Inspect(connection, false).Schema != ReferenceMigration.Id)
            {
                if (exists)
                {
                    if (Scalar(connection, "SELECT 1 FROM sqlite_schema WHERE name='__EFMigrationsLock'") != null &&
                        Scalar(connection, "SELECT 1 FROM __EFMigrationsLock LIMIT 1") != null)
                        throw new StorageException("Migration interrupted. Review the recovery copies before retrying.");
                    Snapshot(connection, BackupReason.BeforeMigration);
                    Upgrade(connection, ValidateSchema(connection, false));
                }
                else db.Database.Migrate();
            }
            Inspect(connection);
        }
        if (!exists) File.Move(target, path);
        using var live = Open(path);
        var health = Inspect(live);
        installation = health.Installation;
        ready = true;
        return health;
    }, false);

    public Task<DatabaseHealth> CheckAsync() => Run(() =>
    {
        using var connection = OpenLive();
        return Inspect(connection);
    });

    public Task<Company> CreateAsync(CompanyProfile profile) => Run(() =>
    {
        profile.Validate();
        using var connection = OpenLive();
        using var db = Context(connection);
        using var transaction = db.Database.BeginTransaction();
        ValidateSchema(connection, true, (SqliteTransaction)transaction.GetDbTransaction());
        var q = new Query((SqliteTransaction)transaction.GetDbTransaction());
        var actor = Require(q);
        if (!Owner(q, actor.User)) throw Denied();
        var now = DateTime.UtcNow;
        var row = new CompanyRow { Id = Guid.NewGuid(), Profile = profile, Created = now, Modified = now, Version = 1 };
        db.Add(row);
        db.SaveChanges();
        Seed(q, row.Id, actor.User);
        transaction.Commit();
        return row.Value();
    });

    public Task<T> ExecuteAsync<T>(CompanyContext context, Func<ICompanyOperation, T> operation,
        CancellationToken cancellation = default) => Run(() =>
    {
        using var connection = OpenLive();
        using var db = Context(connection, context.CompanyId);
        using var transaction = db.Database.BeginTransaction();
        ValidateSchema(connection, true, (SqliteTransaction)transaction.GetDbTransaction());
        var q = new Query((SqliteTransaction)transaction.GetDbTransaction());
        Guard(q, context.CompanyId);
        var row = db.Set<CompanyRow>().SingleOrDefault() ?? throw new StorageException("Unknown company.");
        var session = new CompanyOperation(db, row, p => Guard(q, context.CompanyId, p));
        var result = operation(session);
        if (result is Task) throw new ArgumentException("Operations must be synchronous.");
        cancellation.ThrowIfCancellationRequested();
        if (session.Cancelled) transaction.Rollback();
        else transaction.Commit();
        return result;
    }, token: cancellation);
}
