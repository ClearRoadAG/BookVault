using BookVault.Application;
using BookVault.Domain;
using BookVault.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Diagnostics;
using System.IO;
using Xunit.Abstractions;

public sealed class DatabaseTests(ITestOutputHelper output) : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory();
    private string FileName => Path.Combine(root.FullName, "test.db");
    private string Copies => Path.Combine(root.FullName, "copies");
    private LocalDatabase Db => field ??= new(FileName, Copies);
    private static readonly CompanyProfile Profile = new("Synthetic", null, "US", "USD", 2, "UTC", 1, 1);
    private static CompanyLimit Limit(Guid owner) => new(owner, Guid.NewGuid(), "USD", 1.23m);
    [Fact]
    public async Task OffThreadAndExclusive()
    {
        await Db.InitializeAsync();
        var a = await Db.CreateAsync(Profile);
        using var release = new ManualResetEventSlim();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = Db.ExecuteAsync(new(a.Id), x =>
        {
            started.SetResult();
            return release.Wait(TimeSpan.FromSeconds(10));
        });
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        try
        {
            Assert.False(pending.IsCompleted);
            var second = new LocalDatabase(FileName, Copies);
            await Assert.ThrowsAsync<StorageException>(() => second.InitializeAsync());
        }
        finally { release.Set(); }
        Assert.True(await pending);
    }

    [Fact]
    public async Task WalAndUnrelatedInstallation()
    {
        await Db.InitializeAsync();
        using var c = LocalDatabase.Open(FileName);
        LocalDatabase.Scalar(c, "PRAGMA journal_mode=WAL");
        await Db.CreateAsync(Profile);
        var file = await Db.BackupAsync();
        var info = await Db.VerifyAsync(file);
        Assert.Equal(1, info.Health.Companies);
        var other = new LocalDatabase(FileName + ".other", Copies);
        await other.InitializeAsync();
        await Assert.ThrowsAsync<StorageException>(() => other.RestoreAsync(file, info.Sha256));
        Assert.Equal(0, (await other.CheckAsync()).Companies);
    }

    public void Dispose() => root.Delete(true);

    [Fact]
    public async Task IsolationAndConstraints()
    {
        Assert.Equal(0, (await Db.InitializeAsync()).Companies);
        var a = await Db.CreateAsync(Profile);
        var b = await Db.CreateAsync(Profile);
        var limit = Limit(a.Id);
        await Db.ExecuteAsync(new(a.Id), x => { x.AddLimit(limit); return true; });
        await Db.ExecuteAsync(new(b.Id), x =>
        {
            Assert.Null(x.FindLimit(limit.Id));
            Assert.Throws<ArgumentException>(() => x.AddLimit(limit));
            return true;
        });
        using var c = LocalDatabase.Open(FileName);
        Assert.Throws<SqliteException>(() => LocalDatabase.Scalar(c, $"UPDATE Limits SET CompanyId='{b.Id.ToString().ToUpperInvariant()}'"));
        Assert.Throws<SqliteException>(() => LocalDatabase.Scalar(c, "INSERT INTO Limits VALUES('absent','new','USD',2,1)"));
        Assert.Throws<SqliteException>(() => LocalDatabase.Scalar(c, "DELETE FROM Companies WHERE Id IN (SELECT CompanyId FROM Limits)"));
    }

    [Fact]
    public async Task Rollbacks()
    {
        await Db.InitializeAsync();
        var a = await Db.CreateAsync(Profile);
        var item = Limit(a.Id);
        var duplicate = Limit(a.Id);
        await Db.ExecuteAsync(new(a.Id), x => { x.AddLimit(duplicate); return true; });
        using var stop = new CancellationTokenSource();
        foreach (var mode in new[] { "rollback", "exception", "constraint", "cancel" })
        {
            Task<bool> Run() => Db.ExecuteAsync<bool>(new(a.Id), x =>
            {
                x.Update(Profile with { Name = "Changed" });
                x.AddLimit(item);
                switch (mode)
                {
                    case "rollback": x.Rollback(); break;
                    case "exception": throw new InvalidOperationException();
                    case "constraint": x.AddLimit(duplicate); break;
                    case "cancel": stop.Cancel(); break;
                }
                return true;
            }, stop.Token);
            if (mode == "rollback") await Run();
            else if (mode == "constraint") await Assert.ThrowsAsync<StorageException>(Run);
            else if (mode == "cancel") await Assert.ThrowsAnyAsync<OperationCanceledException>(Run);
            else await Assert.ThrowsAsync<InvalidOperationException>(Run);
            Assert.Equal(a, await Db.ExecuteAsync(new(a.Id), x => x.Current));
            Assert.Null(await Db.ExecuteAsync(new(a.Id), x => x.FindLimit(item.Id)));
        }
    }

    [Fact]
    public async Task Exact()
    {
        await Db.InitializeAsync();
        foreach (var (currency, scale, amount) in new[] { ("JPY",0,9223372036854775807m),
            ("KWD",3,-1.005m), ("USD",2,Enumerable.Repeat(.01m,1000).Sum()), ("USD",8,.00000001m) })
        {
            var a = await Db.CreateAsync(Profile with { Currency = currency, Precision = scale });
            var item = new CompanyLimit(a.Id, Guid.NewGuid(), currency, amount);
            await Db.ExecuteAsync(new(a.Id), x => { x.AddLimit(item); return true; });
            Assert.Equal(item, await Db.ExecuteAsync(new(a.Id), x => x.FindLimit(item.Id)));
        }
        Assert.Throws<OverflowException>(() => Money.Encode(decimal.MaxValue, 2));
        Assert.Throws<ArgumentException>(() => Money.Encode(1.005m, 2));
        Assert.Equal(1m, Money.Round(1.005m, 2));
        Assert.Equal(1.02m, Money.Round(1.015m, 2));
        using var c = LocalDatabase.Open(FileName);
        Assert.Equal(4L, LocalDatabase.Scalar(c, "SELECT count(*) FROM Limits WHERE typeof(Units)='integer'"));
    }

    [Fact]
    public async Task Recovery()
    {
        await Db.InitializeAsync();
        var a = await Db.CreateAsync(Profile);
        var file = await Db.BackupAsync(BackupReason.BeforeUpgrade);
        var info = await Db.VerifyAsync(file);
        await Db.ExecuteAsync(new(a.Id), x => { x.Update(Profile with { Active = false }); return true; });
        await Db.RestoreAsync(file, info.Sha256);
        Assert.Equal(info.Health, await Db.InitializeAsync());
        Assert.Equal(a, await Db.ExecuteAsync(new(a.Id), x => x.Current));
        await Db.CreateAsync(Profile);
        await Assert.ThrowsAsync<StorageException>(() => Db.RestoreAsync(file, info.Sha256));
        var empty = new LocalDatabase(FileName + ".recovered", Copies);
        Assert.Equal(info.Health, await empty.RestoreAsync(file, info.Sha256));
        Assert.Equal(a, await empty.ExecuteAsync(new(a.Id), x => x.Current));
        File.WriteAllText(file, "broken");
        await Assert.ThrowsAsync<StorageException>(() => Db.RestoreAsync(file, info.Sha256));
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)));
        File.WriteAllText(file + ".json", System.Text.Json.JsonSerializer.Serialize(info with { Sha256 = hash }));
        await Assert.ThrowsAsync<StorageException>(() => Db.VerifyAsync(file));
        Assert.Equal(2, (await Db.CheckAsync()).Companies);
    }

    [Fact]
    public async Task Upgrade()
    {
        using (var c = LocalDatabase.Open(FileName, SqliteOpenMode.ReadWriteCreate))
        using (var db = LocalDatabase.Context(c))
        {
            db.GetService<IMigrator>().Migrate(Foundation.Id);
            db.Add(new CompanyRow { Id = Guid.NewGuid(), Profile = Profile, Created = DateTime.UtcNow,
                Modified = DateTime.UtcNow, Version = 1 });
            db.SaveChanges();
            LocalDatabase.Scalar(c, "CREATE TABLE Limits(dummy TEXT)");
        }
        await Assert.ThrowsAsync<StorageException>(() => Db.InitializeAsync());
        using (var c = LocalDatabase.Open(FileName))
        {
            Assert.Equal(1L, LocalDatabase.Scalar(c, "SELECT count(*) FROM __EFMigrationsHistory"));
            LocalDatabase.Scalar(c, "DROP TABLE Limits");
        }
        Assert.Equal(1, (await Db.InitializeAsync()).Companies);
        using (var c = LocalDatabase.Open(FileName))
        using (var db = LocalDatabase.Context(c))
            db.GetService<IMigrator>().Migrate(Foundation.Id);
        var earlier = Directory.GetFiles(Copies);
        Assert.Equal(1, (await Db.InitializeAsync()).Companies);
        var previous = Directory.GetFiles(Copies, "*BeforeMigration*.db").Except(earlier).Single();
        var verified = await Db.VerifyAsync(previous);
        Assert.Equal(Foundation.Id, verified.Health.Schema);
        Assert.Equal(Policies.Id, (await Db.RestoreAsync(previous, verified.Sha256)).Schema);
        Assert.Equal(1, (await Db.InitializeAsync()).Companies);
        using (var c = LocalDatabase.Open(FileName))
            LocalDatabase.Scalar(c, "INSERT INTO __EFMigrationsHistory VALUES('future','11')");
        await Assert.ThrowsAsync<StorageException>(() => Db.InitializeAsync());
    }

    [Fact]
    public async Task Availability()
    {
        var health = await Db.InitializeAsync();
        using (File.Open(FileName, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            await Assert.ThrowsAsync<StorageException>(() => Db.CheckAsync());
        Assert.Equal(health, await Db.CheckAsync());
        var a = await Db.CreateAsync(Profile);
        await Task.WhenAll(Enumerable.Range(1, 10).Select(i => Db.ExecuteAsync(new(a.Id), x =>
        {
            x.Update(Profile with { Name = $"Synthetic {i}" });
            return true;
        })));
        Assert.Equal(11, await Db.ExecuteAsync(new(a.Id), x => x.Current.Version));
    }

    [Fact]
    public async Task InterruptedWriteAndReplacement()
    {
        await Db.InitializeAsync();
        var a = await Db.CreateAsync(Profile);
        using (var connection = LocalDatabase.Open(FileName))
            LocalDatabase.Scalar(connection, "BEGIN IMMEDIATE; DELETE FROM Companies;");
        Assert.Equal(a, await Db.ExecuteAsync(new(a.Id), x => x.Current));
        var other = new LocalDatabase(FileName + ".other", Copies);
        await other.InitializeAsync();
        File.Move(FileName, FileName + ".old");
        File.Move(FileName + ".other", FileName);
        await Assert.ThrowsAsync<StorageException>(() => Db.CreateAsync(Profile));
    }

    [Fact]
    public async Task IntegerOrderAndSum()
    {
        await Db.InitializeAsync();
        var a = await Db.CreateAsync(Profile);
        await Db.ExecuteAsync(new(a.Id), x =>
        {
            foreach (var n in new[] { 10m, -1m, 2m, .01m, .01m })
                x.AddLimit(Limit(a.Id) with { Amount = n });
            return true;
        });
        using var c = LocalDatabase.Open(FileName);
        Assert.Equal(1102L, LocalDatabase.Scalar(c, "SELECT sum(Units) FROM Limits"));
        Assert.Equal("-100,1,1,200,1000", LocalDatabase.Scalar(c, "SELECT group_concat(Units ORDER BY Units) FROM Limits"));
    }

    [Fact]
    public async Task Measurements()
    {
        var timer = Stopwatch.StartNew();
        void Mark(string label)
        {
            output.WriteLine($"METRIC {label} {timer.Elapsed.TotalMilliseconds:F3} ms");
            timer.Restart();
        }
        await Db.InitializeAsync();
        Mark("init");
        var a = await Db.CreateAsync(Profile);
        Mark("insert");
        CompanyContext scope = new(a.Id);
        await Db.ExecuteAsync(scope, x => x.Current);
        Mark("first query");
        await Db.ExecuteAsync(scope, x =>
        {
            for (int i = 0; i < 250; i++) x.AddLimit(Limit(a.Id));
            return true;
        });
        Mark("transaction 250 inserts");
        var before = GC.GetTotalMemory(true);
        timer.Restart();
        for (int i = 0; i < 200; i++) await Db.ExecuteAsync(scope, x => x.Current);
        Mark("200 reads");
        output.WriteLine($"METRIC managed {before} to {GC.GetTotalMemory(true)} bytes");
        timer.Restart();
        var file = await Db.BackupAsync();
        Mark("backup");
        var info = await Db.VerifyAsync(file);
        timer.Restart();
        await Db.RestoreAsync(file, info.Sha256);
        Mark("restore");
    }
}
