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
        return services.AddSingleton(_ => new LocalDatabase(Path.Combine(folder, "Data", "Vault.db"),
                backups ?? Path.Combine(folder, "Backups")))
            .AddSingleton<IDatabase>(s => s.GetRequiredService<LocalDatabase>())
            .AddSingleton<ICompanies>(s => s.GetRequiredService<LocalDatabase>());
    }
}

internal sealed partial class LocalDatabase(string path, string backups) : IDatabase, ICompanies
{
    private readonly SemaphoreSlim gate = new(1);
    private bool ready;

    private async Task<T> Run<T>(Func<T> work, bool requireReady = true, CancellationToken token = default)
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
        catch (Exception e) when (e is SqliteException or DbUpdateException or IOException
            or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            throw new StorageException("Storage operation failed. Check file access, space and integrity.", e);
        }
        finally { gate.Release(); }
    }

    internal static SqliteConnection Open(string file, SqliteOpenMode mode = SqliteOpenMode.ReadWrite)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = file, Mode = mode, Pooling = false, ForeignKeys = true, DefaultTimeout = 3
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

    private static string[] Rows(SqliteConnection connection, string sql)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        using var reader = cmd.ExecuteReader();
        List<string> values = [];
        while (reader.Read()) values.Add(reader.GetString(0));
        return values.ToArray();
    }

    private static DatabaseHealth Inspect(SqliteConnection connection, bool latest = true)
    {
        var versions = Rows(connection, "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId");
        if (versions is not [Foundation.Id, Policies.Id] && (latest || versions is not [Foundation.Id]))
            throw new StorageException("Unsupported schema. Check your BookVault version.");
        if (Scalar(connection, "PRAGMA integrity_check") is not "ok" ||
            Scalar(connection, "PRAGMA foreign_key_check") != null ||
            Scalar(connection, "SELECT IdentityKey FROM Installation WHERE Id=1 AND Product='BookVault'") is not string key)
            throw new StorageException("Database integrity check failed.");
        if (versions.Length == 2)
            Scalar(connection, "SELECT CompanyId,Id,Currency,Precision,Units FROM Limits LIMIT 0");
        using var db = Context(connection);
        _ = db.Set<CompanyRow>().IgnoreQueryFilters().Take(1).ToList();
        return new(key, versions.Last(), Convert.ToInt32(Scalar(connection, "SELECT count(*) FROM Companies")));
    }

    public Task<DatabaseHealth> InitializeAsync() => Run(() =>
    {
        ready = false;
        bool exists = File.Exists(path);
        string target = exists ? path : path + "." + Guid.NewGuid() + ".tmp";
        using (var connection = Open(target, exists ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadWriteCreate))
        {
            using var db = Context(connection);
            if (!exists || Inspect(connection, false).Schema != Policies.Id)
            {
                if (exists) Snapshot(connection, BackupReason.BeforeMigration);
                db.Database.Migrate();
            }
            Inspect(connection);
        }
        if (!exists) File.Move(target, path);
        using var live = Open(path);
        var health = Inspect(live);
        ready = true;
        return health;
    }, false);

    public Task<DatabaseHealth> CheckAsync() => Run(() =>
    {
        using var connection = Open(path);
        return Inspect(connection);
    });

    public Task<Company> CreateAsync(CompanyProfile profile) => Run(() =>
    {
        profile.Validate();
        using var connection = Open(path);
        using var db = Context(connection);
        var now = DateTime.UtcNow;
        var row = new CompanyRow { Id = Guid.NewGuid(), Profile = profile, Created = now, Modified = now, Version = 1 };
        db.Add(row);
        db.SaveChanges();
        return row.Value();
    });

    public Task<T> ExecuteAsync<T>(CompanyContext context, Func<ICompanyOperation,T> operation,
        CancellationToken cancellation = default) => Run(() =>
    {
        using var connection = Open(path);
        using var db = Context(connection, context.CompanyId);
        using var transaction = db.Database.BeginTransaction();
        var row = db.Set<CompanyRow>().SingleOrDefault() ?? throw new StorageException("Unknown company.");
        var session = new CompanyOperation(db, row);
        var result = operation(session);
        if (result is Task) throw new ArgumentException("Operations must be synchronous.");
        cancellation.ThrowIfCancellationRequested();
        if (session.Cancelled) transaction.Rollback();
        else transaction.Commit();
        return result;
    }, token: cancellation);
}
