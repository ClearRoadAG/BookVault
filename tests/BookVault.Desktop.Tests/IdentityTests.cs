using BookVault.Application;
using BookVault.Domain;
using BookVault.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.IO;
using System.Text;
using Xunit.Abstractions;

public sealed partial class IdentityTests(ITestOutputHelper output) : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory();
    private readonly string secret = Guid.NewGuid().ToString();
    private readonly string second = Guid.NewGuid().ToString();
    private readonly ManualClock clock = new();
    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private string FileName => Path.Combine(root.FullName, "test.db");
    private LocalDatabase Open() => new(FileName, root.FullName, clock: clock);
    private static readonly CompanyProfile Profile = new("Alpha", null, "US", "USD", 2, "UTC", 1, 1);
    public void Dispose() => root.Delete(true);
    private async Task<LocalDatabase> Start()
    {
        var db = Open();
        await db.InitializeAsync();
        await db.Setup(" owner ", "Owner", secret, Profile);
        Assert.True(await db.Login("OWNER", secret));
        return db;
    }
    [Fact]
    public void PasswordProfiles()
    {
        var p = new Passwords();
        foreach (var invalid in new[] { "", "short", new string('x', 257), new string(' ', 20) })
            Assert.Throws<ArgumentException>(() => p.Hash(invalid));
        var hash = p.Hash(secret);
        Assert.NotEqual(hash.Split('$')[4], p.Hash(secret).Split('$')[4]);
        Assert.True(p.Verify(secret, hash, out var upgrade));
        Assert.False(upgrade);
        Assert.False(p.Verify(second, hash, out _));
        Assert.False(p.Verify(secret, hash.Replace("65536", "999999999"), out _));
        Assert.False(p.Verify(secret, "bad", out _));
        var salt = Guid.NewGuid().ToByteArray();
        var generator = new Argon2BytesGenerator();
        generator.Init(new Argon2Parameters.Builder(Argon2Parameters.Argon2id).WithMemoryAsKB(65536)
            .WithParallelism(1).WithIterations(2).WithSalt(salt).Build());
        byte[] tag = new byte[32];
        generator.GenerateBytes(Encoding.UTF8.GetBytes(secret), tag);
        var legacy = "$argon2id$v=19$m=65536,t=2,p=1$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(tag);
        Assert.True(p.Verify(secret, legacy, out upgrade));
        Assert.True(upgrade);
    }
    [Fact]
    public async Task InterruptedSetupAndSessionBoundaries()
    {
        var db = Open();
        await db.InitializeAsync();
        await Assert.ThrowsAsync<ArgumentException>(() => db.Setup("owner", "Owner", secret, Profile with { Currency = "INVALID" }));
        Assert.True(await db.NeedsSetup());
        await db.Setup("owner", "Owner", secret, Profile);
        Assert.True(await db.Login("owner", secret));
        var a = (await db.Current())!.Company;
        await db.ExecuteAsync(new(a), op => { op.Update(Profile with { Active = false }); return true; });
        Assert.False(await db.Allowed(a, "company.view"));
        for (int i = 0; i < 47; i++)
        {
            clock.Now = clock.Now.AddMinutes(10);
            Assert.NotNull(await db.Current(true));
        }
        clock.Now = clock.Now.AddMinutes(10);
        Assert.Null(await db.Current(true));
        Assert.True(await db.Login("owner", secret));
        using (var lease = File.Open(FileName + ".lock", FileMode.Open, FileAccess.Write, FileShare.None))
            await Assert.ThrowsAsync<StorageException>(() => db.Logout());
        Assert.Null(await db.Current());
    }

    [Fact]
    public async Task Lifecycle()
    {
        var db = await Start();
        Assert.False(await db.NeedsSetup());
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Setup("two", "Two", secret, null));
        await db.Logout();
        Assert.Null(await db.Current());
        Assert.False(await db.Login("missing", secret));
        for (int i = 0; i < 5; i++) Assert.False(await db.Login("owner", second));
        Assert.False(await db.Login("owner", secret));
        clock.Now = clock.Now.AddMinutes(2);
        Assert.True(await db.Login("owner", secret));
        await Assert.ThrowsAsync<ArgumentException>(() => db.ChangePassword(secret, secret));
        await db.ChangePassword(secret, second);
        Assert.Null(await db.Current());
        Assert.False(await db.Login("owner", secret));
        Assert.True(await db.Login("owner", second));
        var other = Open();
        await other.InitializeAsync();
        Assert.Null(await other.Current());
        clock.Now = clock.Now.AddMinutes(15);
        Assert.Null(await db.Current(true));
        using var c = LocalDatabase.Open(FileName);
        var audit = (string)LocalDatabase.Scalar(c, "SELECT group_concat(Event) FROM SecurityEvents")!;
        Assert.Contains("login.failed", audit);
        Assert.Contains("password.changed", audit);
        Assert.DoesNotContain(secret, audit);
        Assert.DoesNotContain("argon", audit);
    }
    private sealed class NetworkProbe : EventListener
    {
        internal int Attempts;
        protected override void OnEventSourceCreated(EventSource source)
        {
            if (source.Name is "System.Net.Http" or "System.Net.Sockets" or "System.Net.NameResolution")
                EnableEvents(source, EventLevel.Informational);
        }
        protected override void OnEventWritten(EventWrittenEventArgs e)
        {
            if (e.EventName is "RequestStart" or "ConnectStart" or "ResolutionStart") Interlocked.Increment(ref Attempts);
        }
    }

    [Fact]
    public async Task Isolation()
    {
        using var probe = new NetworkProbe();
        var admin = await Start();
        var a = (await admin.Current())!.Company;
        var b = (await admin.CreateAsync(Profile with { Name = "Beta" })).Id;
        var ar = await admin.Roles(a);
        var read = ar.Single(x => x.Name == "Read-only User").Id;
        var full = ar.Single(x => x.Name == "Company Administrator").Id;
        var record = new CompanyLimit(a, Guid.NewGuid(), "USD", 123.45m);
        await admin.ExecuteAsync(new(a), x => { x.AddLimit(record); return true; });
        await admin.Create(a, " test ", "Test", null, second, read);
        await Assert.ThrowsAsync<ArgumentException>(() => admin.Create(a, "ＴＥＳＴ", "Duplicate", null, second, read));
        var id = Assert.Single(await admin.Members(a, "tes")).Id;
        var client = Open();
        await client.InitializeAsync();
        Assert.True(await client.Login("Test", second));
        Assert.True(await client.Allowed(a, "company.view"));
        Assert.False(await client.Allowed(a, "transactions.edit"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.Switch(b));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.Assign(a, "test", full, true));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.SaveRole(a, null, "New", true, ["company.view"]));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.ExecuteAsync(new(a), x => { x.Update(Profile); return true; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.BackupAsync());
        await admin.Switch(b);
        var accountant = (await admin.Roles(b)).Single(x => x.Name == "Accountant").Id;
        await Assert.ThrowsAsync<InvalidOperationException>(() => admin.Assign(b, "test", full, true));
        await admin.Assign(b, "test", accountant, true);
        await client.Switch(b);
        Assert.True(await client.Allowed(b, "transactions.edit"));
        Assert.False(await client.Allowed(a, "company.view"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.ExecuteAsync(new(a), x => x.FindLimit(record.Id)));
        Assert.Null(await client.ExecuteAsync(new(b), x => x.FindLimit(record.Id)));
        await admin.Assign(b, "test", accountant, false);
        Assert.False(await client.Allowed(b, "company.view"));
        await client.Switch(a);
        await admin.Switch(a);
        await admin.SaveRole(a, null, "Custom", true, ["company.view", "reports.view"]);
        var custom = (await admin.Roles(a)).Single(r => !r.Builtin);
        await admin.Assign(a, "test", custom.Id, true);
        Assert.True(await client.Allowed(a, "reports.view"));
        await admin.SaveRole(a, custom.Id, "Limited", true, ["company.view"]);
        Assert.False(await client.Allowed(a, "reports.view"));
        await admin.SaveRole(a, custom.Id, "Limited", false, ["company.view"]);
        Assert.False(await client.Allowed(a, "company.view"));
        await admin.Assign(a, "test", read, true, clock.Now.ToUnixTimeSeconds());
        Assert.False(await client.Allowed(a, "company.view"));
        await admin.Assign(a, "test", full, true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.Assign(a, "test", read, true));
        var owner = (await admin.Current())!.User;
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.Reset(a, owner, secret));
        await admin.Edit(a, id, "Changed", null, false);
        Assert.Null(await client.Current());
        Assert.False(await client.Login("test", second));
        await admin.Edit(a, id, "Changed", null, true);
        Assert.True(await client.Login("test", second));
        Assert.Equal("Changed", (await client.Current())!.Display);
        await admin.Reset(a, id, secret);
        Assert.Null(await client.Current());
        Assert.True(await client.Login("test", secret));
        Assert.Equal(0, probe.Attempts);
        var backup = await admin.BackupAsync();
        var info = await admin.VerifyAsync(backup);
        await admin.RestoreAsync(backup, info.Sha256);
        Assert.Null(await client.Current());
        Assert.Null(await admin.Current());
        Assert.True(await admin.Login("owner", secret));
        Assert.Equal(record, await admin.ExecuteAsync(new(a), x => x.FindLimit(record.Id)));
        using var c = LocalDatabase.Open(FileName);
        Assert.Throws<SqliteException>(() => LocalDatabase.Scalar(c, "INSERT INTO Members SELECT * FROM Members"));
        Assert.Throws<SqliteException>(() => LocalDatabase.Scalar(c, $"UPDATE Members SET Role='{accountant.ToString().ToUpperInvariant()}' WHERE Company='{a.ToString().ToUpperInvariant()}'"));
        Assert.Throws<SqliteException>(() => LocalDatabase.Scalar(c, "UPDATE Users SET Login='SAME'"));
    }
    [Fact]
    public async Task MeasurementsAndM2()
    {
        async Task Measure(string label, Func<Task> work)
        {
            var timer = Stopwatch.StartNew();
            await work();
            output.WriteLine($"M3 {label} {timer.Elapsed.TotalMilliseconds:F2} ms");
        }
        for (int i = 0; i < 3; i++)
        {
            var file = FileName + i;
            var db = new LocalDatabase(file, root.FullName);
            var a = Guid.NewGuid();
            var item = Guid.NewGuid();
            using (var connection = LocalDatabase.Open(file, SqliteOpenMode.ReadWriteCreate))
            using (var context = LocalDatabase.Context(connection))
            {
                context.GetService<IMigrator>().Migrate(Integrity.Id);
                context.Add(new CompanyRow { Id = a, Profile = Profile, Created = DateTime.UtcNow, Modified = DateTime.UtcNow, Version = 1 });
                context.Add(new LimitRow(a, item, "USD", 2, 9007199254740993));
                context.SaveChanges();
            }
            await Measure("migration", () => db.InitializeAsync());
            var p = new Passwords();
            string hash = "";
            await Measure("hash", () => { hash = p.Hash(secret); return Task.CompletedTask; });
            await Measure("verify", () => { Assert.True(p.Verify(secret, hash, out _)); return Task.CompletedTask; });
            await db.Setup("owner", "Owner", secret, null);
            await Measure("login", async () => Assert.True(await db.Login("owner", secret)));
            Assert.Equal(90071992547409.93m, await db.ExecuteAsync(new(a), x => x.FindLimit(item)!.Amount));
            var b = (await db.CreateAsync(Profile)).Id;
            await Measure("switch", () => db.Switch(b));
            await Measure("authorization", async () => Assert.True(await db.Allowed(b, "company.manage")));
            await Measure("members", () => db.Members(b));
            await Measure("roles", () => db.Roles(b));
            var before = GC.GetTotalMemory(true);
            for (int n = 0; n < 200; n++) Assert.True(await db.Allowed(b, "company.view"));
            output.WriteLine($"M3 managed {before} to {GC.GetTotalMemory(true)} bytes");
        }
    }
}
