using BookVault.Application;
using BookVault.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Security.Cryptography;
using System.Text;

namespace BookVault.Infrastructure;

internal sealed partial class LocalDatabase
{
    private const string Catalog = """
        SELECT json_array(type,name,tbl_name,sql) FROM sqlite_schema
        WHERE name NOT GLOB 'sqlite_stat[1-4]' ORDER BY type,name
        """;

    // Derive trusted DDL from the shipped migrations, never from the candidate.
    private static readonly Lazy<Dictionary<string, string[]>> Expected = new(() =>
    {
        using var c = Open(":memory:", SqliteOpenMode.ReadWriteCreate);
        using var context = Context(c);
        var result = new Dictionary<string, string[]>();
        foreach (var id in new[] { Foundation.Id, Policies.Id, Integrity.Id, IdentityMigration.Id, ImportMigration.Id, ReferenceMigration.Id, BooksMigration.Id, ScaleMigration.Id })
        {
            context.GetService<IMigrator>().Migrate(id);
            result.Add(id, Rows(c, Catalog));
        }
        return result;
    });

    private static string ValidateSchema(SqliteConnection c, bool latest, SqliteTransaction? transaction = null)
    {
        var catalog = Rows(c, Catalog, transaction);
        var version = Expected.Value.FirstOrDefault(pair => catalog.SequenceEqual(pair.Value)).Key;
        if (version == null || latest && version != ScaleMigration.Id)
            throw new StorageException("Incompatible database definitions. Preserve the file for review.");
        var history = Rows(c, "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId", transaction);
        if (history.Any(id => string.CompareOrdinal(id, ScaleMigration.Id) > 0))
            throw new StorageException("Newer database version. Check for an application update.");
        if (!history.SequenceEqual(Expected.Value.Keys.Where(id => string.CompareOrdinal(id, version) <= 0)))
            throw new StorageException("Unsupported migration history.");
        return version;
    }

    private static void ValidateContent(SqliteConnection c, string version)
    {
        using var cmd = c.CreateCommand();
        int unsupported = 0;
        cmd.CommandText = "SELECT Profile_Currency,Profile_Precision FROM Companies";
        using (var r = cmd.ExecuteReader())
            while (r.Read())
                if (!Money.Supports(r.GetString(0), r.GetInt32(1)))
                    unsupported++;
        if (unsupported > 0)
            throw new StorageException($"Unsupported currency scale in {unsupported} company profiles. Review before migration.");
        if (version != Foundation.Id && Scalar(c, "SELECT 1 FROM Limits WHERE typeof(Units)<>'integer' LIMIT 1") != null)
            throw new StorageException("Invalid financial storage.");
        if ((version == Integrity.Id || version == IdentityMigration.Id || version is ImportMigration.Id or ReferenceMigration.Id or BooksMigration.Id or ScaleMigration.Id) && Scalar(c, """
            SELECT 1 FROM Limits l WHERE NOT EXISTS
              (SELECT 1 FROM LimitOwners o WHERE o.Id=l.Id AND o.CompanyId=l.CompanyId) LIMIT 1
            """) != null)
            throw new StorageException("Invalid limit ownership.");
    }

    // Include every business column, count and exact owner total, even beyond Int64 SUM.
    private static string Fingerprint(SqliteConnection c, string version)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Append(string value) => hash.AppendData(Encoding.UTF8.GetBytes(value + "\n"));
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT * FROM Companies ORDER BY Id";
        long companies = 0, limits = 0;
        using (var r = cmd.ExecuteReader())
            while (r.Read())
            {
                companies++;
                for (int i = 0; i < r.FieldCount; i++)
                    Append(System.Text.Json.JsonSerializer.Serialize(r.GetValue(i) is DBNull ? null : r.GetValue(i)));
            }
        string owner = "";
        System.Numerics.BigInteger total = 0;
        if (version != Foundation.Id)
        {
            cmd.CommandText = "SELECT CompanyId,Units,json_array(CompanyId,Id,Currency,Precision,Units) FROM Limits ORDER BY CompanyId,Id";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (owner != r.GetString(0))
                {
                    Append(total.ToString());
                    owner = r.GetString(0);
                    total = 0;
                }
                total += r.GetInt64(1);
                limits++;
                Append(r.GetString(2));
            }
        }
        Append($"{companies}/{limits}/{total}");
        if(version is ImportMigration.Id or ReferenceMigration.Id or BooksMigration.Id or ScaleMigration.Id)
        {
            foreach(var table in new[]{"Profiles","Imports","Historical"}.Concat(version is BooksMigration.Id or ScaleMigration.Id ? new[]{"ReferenceEvents","Books"} : version == ReferenceMigration.Id ? ["ReferenceEvents"] : Array.Empty<string>()))
            {
                cmd.CommandText=$"SELECT * FROM {table} ORDER BY rowid";
                using var reader=cmd.ExecuteReader();
                while(reader.Read())
                {
                    Append(table);
                    for(int i=0;i<reader.FieldCount;i++)
                    {
                        // Length-frame immutable JSON verbatim instead of escaping the whole document again.
                        if(table=="Books" && reader.GetName(i)=="Payload")
                        {
                            var payload=reader.GetString(i);
                            Append(payload.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
                            Append(payload);
                        }
                        else Append(Json(reader.GetValue(i)));
                    }
                }
            }
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static void Upgrade(SqliteConnection c, string version)
    {
        if (Scalar(c, "SELECT 1 FROM __EFMigrationsLock LIMIT 1") != null)
            throw new StorageException("Migration interrupted. Review the recovery copies before retrying.");
        var before = Fingerprint(c, version);
        using var context = Context(c);
        context.Database.Migrate();
        if (Inspect(c).Schema != ScaleMigration.Id || Fingerprint(c, ScaleMigration.Id) != before)
            throw new StorageException("Migration verification failed. Retain the pre-migration backup.");
        if(version==BooksMigration.Id)
        {
            using var tx=c.BeginTransaction();
            var q=new Query(tx);
            foreach(var company in q.Read("SELECT DISTINCT Company FROM Books",r=>r.GetGuid(0)))
                Project(q,company,0,null);
            tx.Commit();
        }
    }
}
