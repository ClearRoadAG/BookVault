using BookVault.Application;
using BookVault.Infrastructure;
using System.Diagnostics;
using System.IO;
using Microsoft.Data.Sqlite;
using static BookVault.Application.Work;

public sealed partial class IdentityTests
{
    [Fact]
    public async Task FreshRecoveryRehearsal()
    {
        var db = await Start();
        var id = (await db.Current())!.Company;
        var day = new DateOnly(2026, 1, 1);
        await db.Append(id, 0, new(Account, "A", day, "Cash", "Asset", "Bank"));
        await db.Append(id, 1, new(Account, "B", day, "Fees", "Income", "Service"));
        await db.Append(id, 2, new(Journal, "J", day, "Test", Account:"A", Offset:"B", Amount:3.57m));
        var timer = Stopwatch.StartNew();
        var file = await db.BackupAsync();
        var info = await db.VerifyAsync(file);
        output.WriteLine($"M8 backup and verify {timer.ElapsedMilliseconds} ms");
        var path = Path.Combine(root.FullName, "empty", "Vault.db");
        LocalDatabase Restart() => new(path, root.FullName);
        var fresh = Restart();
        await Assert.ThrowsAsync<StorageException>(() => fresh.RecoverFreshAsync(file, new string('0', 64)));
        Assert.False(File.Exists(path));
        timer.Restart();
        Assert.Equal(info.Health, await fresh.RecoverFreshAsync(file, info.Sha256.ToLowerInvariant()));
        // Compare before login adds new audit rows. Never print credential material.
        using (var restored = new SqliteConnection(new SqliteConnectionStringBuilder
               { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()))
        {
            restored.Open();
            using var check = restored.CreateCommand();
            check.CommandText = "ATTACH DATABASE $snapshot AS saved";
            check.Parameters.AddWithValue("$snapshot", file);
            check.ExecuteNonQuery();
            check.CommandText = "SELECT COUNT(*) FROM saved.Users s JOIN main.Users m USING(Id) WHERE s.Stamp=m.Stamp";
            Assert.Equal(0L, check.ExecuteScalar());
            foreach (var table in new[] { "SecurityEvents", "Companies", "Users", "Roles", "Members", "Grants", "Setup" })
            {
                var columns = table == "Users"
                    ? "Id,Login,Display,Email,Digest,Enabled,Created,Modified,Changed,LastLogin,Failures,Retry"
                    : "*";
                check.CommandText = $"""
                    SELECT EXISTS(SELECT 1 FROM saved.{table})
                       AND NOT EXISTS(SELECT {columns} FROM saved.{table} EXCEPT SELECT {columns} FROM main.{table})
                       AND NOT EXISTS(SELECT {columns} FROM main.{table} EXCEPT SELECT {columns} FROM saved.{table})
                    """;
                Assert.True((long)check.ExecuteScalar()! == 1, table);
            }
        }
        output.WriteLine($"M8 fresh recovery {timer.ElapsedMilliseconds} ms");
        Assert.Null(await fresh.Current());
        for (int i = 0; i < 2; i++)
        {
            var next = Restart();
            Assert.Equal(info.Health, await next.InitializeAsync());
            Assert.True(await next.Login("owner", secret));
            Assert.Equal(3.57m, (await next.Book(id)).Report(Statement.TrialBalance, default, day)[^1].Debit);
            Assert.Empty(await next.Diagnose(id));
            await Assert.ThrowsAsync<StorageException>(() => next.RecoverFreshAsync(file, info.Sha256));
            Assert.Equal(3, (await next.Book(id)).Revision);
        }
        Assert.Equal(info, await db.VerifyAsync(file));
    }
}
