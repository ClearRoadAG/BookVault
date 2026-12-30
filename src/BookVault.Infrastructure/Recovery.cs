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

    private string Snapshot(SqliteConnection db, BackupReason reason, DatabaseHealth? inspected = null)
    {
        if (!Path.IsPathFullyQualified(backups) || backups.StartsWith(@"\\"))
            throw new StorageException("Choose a local backup directory.");
        Directory.CreateDirectory(backups);
        var file = Path.Combine(backups, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{reason}-{Guid.NewGuid():N}.db");
        var health = inspected ?? Inspect(db, false);
        var pending = file + ".partial";
        try
        {
            using (var copy = Open(pending, SqliteOpenMode.ReadWriteCreate))
            {
                db.BackupDatabase(copy);
                if (Scalar(copy, "PRAGMA journal_mode=DELETE") is not "delete")
                    throw new StorageException("Could not finalize standalone backup.");
                if (Inspect(copy, false) != health || (health.Schema is ImportMigration.Id or ReferenceMigration.Id or BooksMigration.Id or ScaleMigration.Id) &&
                    Fingerprint(db,health.Schema)!=Fingerprint(copy,health.Schema)) throw new StorageException("Backup mismatch.");
                // Keep safety copies even when a damaged projection is the reason for replacement.
                if (health.Schema == ScaleMigration.Id && reason != BackupReason.BeforeRestore)
                    ValidateProjections(copy);
            }
            using var stream = File.OpenRead(pending);
            var info = new BackupInfo(health, reason, DateTime.UtcNow, Convert.ToHexString(SHA256.HashData(stream)));
            stream.Position = 0;
            if (Convert.ToHexString(SHA256.HashData(stream)) != info.Sha256)
                throw new StorageException("Backup checksum mismatch.");
            using (var manifest = new FileStream(pending + ".json", FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(manifest, info);
                manifest.Flush(true);
            }
            // Publish the database last. A crash can leave only unselectable staging files or orphan metadata.
            if (ReadManifest(pending) != info) throw new StorageException("Backup metadata mismatch.");
            stream.Dispose();
            File.Move(pending + ".json", file + ".json");
            File.Move(pending, file);
            return file;
        }
        finally
        {
            File.Delete(pending);
            File.Delete(pending + ".json");
        }
    }

    public Task<BackupInfo> VerifyAsync(string file) => Run(() => Verify(file), false);

    private static BackupInfo ReadManifest(string file)
    {
        if (!Path.IsPathFullyQualified(file) || file.StartsWith(@"\\") ||
            File.Exists(file + "-shm") || File.Exists(file + "-wal") || File.Exists(file + "-journal"))
            throw new StorageException("Select a standalone local backup.");
        var info = JsonSerializer.Deserialize<BackupInfo>(File.ReadAllText(file + ".json"));
        return info is { Health: not null, Sha256.Length: 64 } ? info :
            throw new StorageException("Missing backup metadata.");
    }

    private static BackupInfo Verify(string file)
    {
        if (file.EndsWith(".partial", StringComparison.OrdinalIgnoreCase))
            throw new StorageException("Incomplete backup.");
        var info = ReadManifest(file);
        using var stream = File.OpenRead(file);
        if (info.Sha256 != Convert.ToHexString(SHA256.HashData(stream)))
            throw new StorageException("Backup checksum mismatch.");
        using var copy = Open(file, SqliteOpenMode.ReadOnly);
        if (Inspect(copy, false) != info.Health) throw new StorageException("Backup metadata mismatch.");
        if (info.Health.Schema == ScaleMigration.Id) ValidateProjections(copy);
        return info;
    }

    private static string[] Owners(SqliteConnection db) => Rows(db, "SELECT Id FROM Companies ORDER BY Id");

    public Task<DatabaseHealth> RestoreAsync(string file, string expectedSha256) =>
        RestoreCore(file, expectedSha256, false);

    public Task<DatabaseHealth> RecoverFreshAsync(string file, string expectedSha256) =>
        RestoreCore(file, expectedSha256.Trim().ToUpperInvariant(), true);

    private Task<DatabaseHealth> RestoreCore(string file, string expectedSha256, bool freshOnly) => Run(() =>
    {
        if (file.EndsWith(".partial", StringComparison.OrdinalIgnoreCase))
            throw new StorageException("Incomplete backup.");
        var info = ReadManifest(file);
        using var pin = File.OpenRead(file);
        if (info.Sha256 != expectedSha256 || Convert.ToHexString(SHA256.HashData(pin)) != expectedSha256 ||
            string.Equals(Path.GetFullPath(file), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
            throw new StorageException("Confirm the selected backup before restoring.");

        var staged = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            // Only standalone, pinned backups are byte-copied. Never copy a live WAL database this way.
            using (var output = new FileStream(staged, FileMode.CreateNew, FileAccess.ReadWrite))
            {
                pin.Position = 0;
                pin.CopyTo(output);
                output.Flush(true);
                output.Position = 0;
                if (Convert.ToHexString(SHA256.HashData(output)) != expectedSha256)
                    throw new StorageException("Staging checksum mismatch.");
            }
            using var source = Open(staged);
            if (Inspect(source, false) != info.Health)
                throw new StorageException("Staged backup mismatch.");
            var originalOwners = Owners(source);
            if (info.Health.Schema != ScaleMigration.Id) Upgrade(source, info.Health.Schema);
            var expected = info.Health with { Schema = ScaleMigration.Id };
            if (!originalOwners.SequenceEqual(Owners(source)))
                throw new StorageException("Recovery copy validation failed.");
            ValidateProjections(source);
            return Install(source, expected, freshOnly);
        }
        finally { File.Delete(staged); }
    }, false);

    private DatabaseHealth Install(SqliteConnection source, DatabaseHealth expected, bool freshOnly)
    {
        var owners = Owners(source);
        bool exists = File.Exists(path);
        if (freshOnly && (exists || ready))
            throw new StorageException("Recovery requires an empty profile.");
        if (exists)
        {
            using var current = Open(path);
            var inspected = Inspect(current, false);
            if (inspected.Installation != expected.Installation || Owners(current).Except(owners).Any())
                throw new StorageException("Restore would replace unrelated data.");
            RequireMaintenance(current);
            if (Scalar(current, "SELECT max(MigrationId) FROM __EFMigrationsHistory") is (ScaleMigration.Id or BooksMigration.Id or ReferenceMigration.Id or ImportMigration.Id or IdentityMigration.Id) &&
               Scalar(current, "SELECT Owner FROM Setup") is string owner && owner != Scalar(source, "SELECT Owner FROM Setup") as string)
                throw new StorageException("Restore requires the same setup owner.");
            Snapshot(current, BackupReason.BeforeRestore, inspected);
        }
        // Invalidate tickets on the staged copy before the atomic SQLite backup.
        Scalar(source, "UPDATE Users SET Stamp=hex(randomblob(16))");
        ticket = null; ready = false;
        if (exists)
        {
            using var destination = Open(path);
            source.BackupDatabase(destination);
        }
        else
        {
            if (new[] { "-wal", "-shm", "-journal" }.Any(s => File.Exists(path + s)))
                throw new StorageException("Preserve orphaned journals before fresh recovery.");
            var fresh = path + "." + Guid.NewGuid() + ".tmp";
            try
            {
                using (var destination = Open(fresh, SqliteOpenMode.ReadWriteCreate))
                {
                    source.BackupDatabase(destination);
                    Scalar(destination, "PRAGMA journal_mode=DELETE");
                }
                File.Move(fresh, path);
            }
            finally { File.Delete(fresh); }
        }
        using var reopened = Open(path);
        var health = Inspect(reopened);
        if (health != expected || !owners.SequenceEqual(Owners(reopened)) ||
            Fingerprint(source, ScaleMigration.Id) != Fingerprint(reopened, ScaleMigration.Id))
            throw new StorageException("Restore verification failed. Keep the recovery copies.");
        ValidateProjections(reopened);
        installation = health.Installation;
        ready = true;
        return health;
    }
}
