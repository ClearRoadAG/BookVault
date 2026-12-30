using BookVault.Application;
using BookVault.Infrastructure;
using System.Diagnostics;
using System.IO;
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
