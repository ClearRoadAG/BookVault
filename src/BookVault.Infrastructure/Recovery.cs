using System.Security.Cryptography;
using System.Text.Json;
using BookVault.Application;
using Microsoft.Data.Sqlite;


namespace BookVault.Infrastructure;

internal sealed partial class LocalDatabase
{
    public Task<string> BackupAsync(BackupReason reason = BackupReason.Manual) => Run(() =>
    {
        using var db = OpenLive();
        RequireMaintenance(db);
        return Snapshot(db, reason);
    });

    private void RequireMaintenance(SqliteConnection db)
    {
        if (Scalar(db, "SELECT max(MigrationId) FROM __EFMigrationsHistory") is not (ScaleMigration.Id or BooksMigration.Id or ReferenceMigration.Id or ImportMigration.Id or IdentityMigration.Id) ||
            Scalar(db, "SELECT 1 FROM Setup") == null) return;
        using var tx = db.BeginTransaction();
        var q = new Query(tx);
        if (!Owner(q, Require(q).User)) throw Denied();
    }

    private string Snapshot(SqliteConnection db, BackupReason reason)
    {
        if (!Path.IsPathFullyQualified(backups) || backups.StartsWith(@"\\"))
            throw new StorageException("Choose a local backup directory.");
        Directory.CreateDirectory(backups);
        var file = Path.Combine(backups, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{reason}-{Guid.NewGuid():N}.db");
        var health = Inspect(db, false);
        using (var copy = Open(file, SqliteOpenMode.ReadWriteCreate))
        {
            db.BackupDatabase(copy);
            Scalar(copy, "PRAGMA journal_mode=DELETE");
            if (Inspect(copy, false) != health || (health.Schema is ImportMigration.Id or ReferenceMigration.Id or BooksMigration.Id or ScaleMigration.Id) &&
                Fingerprint(db,health.Schema)!=Fingerprint(copy,health.Schema)) throw new StorageException("Backup mismatch.");
        }
        using var stream = File.OpenRead(file);
        var info = new BackupInfo(health, reason, DateTime.UtcNow, Convert.ToHexString(SHA256.HashData(stream)));
        File.WriteAllText(file + ".json", JsonSerializer.Serialize(info));
        Verify(file);
        return file;
    }

    public Task<BackupInfo> VerifyAsync(string file) => Run(() => Verify(file), false);

    private static BackupInfo Verify(string file)
    {
        if (!Path.IsPathFullyQualified(file) || file.StartsWith(@"\\") ||
            File.Exists(file + "-wal") || File.Exists(file + "-journal"))
            throw new StorageException("Select a standalone local backup.");
        var info = JsonSerializer.Deserialize<BackupInfo>(File.ReadAllText(file + ".json"));
        using var stream = File.OpenRead(file);
        if (info == null || info.Sha256 != Convert.ToHexString(SHA256.HashData(stream)))
            throw new StorageException("Backup checksum mismatch.");
        using var copy = Open(file, SqliteOpenMode.ReadOnly);
        if (Inspect(copy, false) != info.Health) throw new StorageException("Backup metadata mismatch.");
        return info;
    }

    private static string[] Owners(SqliteConnection db) => Rows(db, "SELECT Id FROM Companies ORDER BY Id");

    public Task<DatabaseHealth> RestoreAsync(string file, string expectedSha256) => Run(() =>
    {
        var info = Verify(file);
        using var pin = File.OpenRead(file);
        if (info.Sha256 != expectedSha256 || Convert.ToHexString(SHA256.HashData(pin)) != expectedSha256 ||
            string.Equals(Path.GetFullPath(file), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
            throw new StorageException("Confirm the selected backup before restoring.");
        using var original = Open(file, SqliteOpenMode.ReadOnly);
        var staged = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            using var source = Open(staged, SqliteOpenMode.ReadWriteCreate);
            original.BackupDatabase(source);
            if (Inspect(source, false) != info.Health)
                throw new StorageException("Staged backup mismatch.");
            if (info.Health.Schema != ScaleMigration.Id) Upgrade(source, info.Health.Schema);
            var expected = info.Health with { Schema = ScaleMigration.Id };
            if (Inspect(source) != expected || !Owners(original).SequenceEqual(Owners(source)))
                throw new StorageException("Recovery copy validation failed.");
            return Install(source, expected);
        }
        finally { File.Delete(staged); }
    }, false);

    private DatabaseHealth Install(SqliteConnection source, DatabaseHealth expected)
    {
        var owners = Owners(source);
        bool exists = File.Exists(path);
        if (exists)
        {
            using var current = Open(path);
            if (Inspect(current, false).Installation != expected.Installation || Owners(current).Except(owners).Any())
                throw new StorageException("Restore would replace unrelated data.");
            RequireMaintenance(current);
            if (Scalar(current, "SELECT max(MigrationId) FROM __EFMigrationsHistory") is (ScaleMigration.Id or BooksMigration.Id or ReferenceMigration.Id or ImportMigration.Id or IdentityMigration.Id) &&
               Scalar(current, "SELECT Owner FROM Setup") is string owner && owner != Scalar(source, "SELECT Owner FROM Setup") as string)
                throw new StorageException("Restore requires the same setup owner.");
            Snapshot(current, BackupReason.BeforeRestore);
        }
        // Invalidate tickets on the staged copy before the atomic SQLite backup.
        Scalar(source, "UPDATE Users SET Stamp=hex(randomblob(16))");
        ticket = null; ready = false;
        using (var destination = Open(path, exists ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadWriteCreate))
            source.BackupDatabase(destination);
        using var reopened = Open(path);
        var health = Inspect(reopened);
        if (health != expected || !owners.SequenceEqual(Owners(reopened)) ||
            Fingerprint(source, ScaleMigration.Id) != Fingerprint(reopened, ScaleMigration.Id))
            throw new StorageException("Restore verification failed. Keep the recovery copies.");
        installation = health.Installation;
        ready = true;
        return health;
    }
}
