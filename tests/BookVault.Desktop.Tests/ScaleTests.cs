using BookVault.Application;
using BookVault.Infrastructure;
using System.Diagnostics;
using System.Text.Json;
using static BookVault.Application.Work;

public sealed partial class IdentityTests
{
    [Fact]
    public async Task ScaleBaseline()
    {
        var db=await Start();
        var session=(await db.Current())!;
        var id=session.Company;
        var day=new DateOnly(2026,1,1);
        await db.Book(id,0,new(Account,"A",day,"Bank","Asset","Cash"));
        var b=await db.Book(id,1,new(Account,"B",day,"Fees","Income","Services"));
        b=await db.Book(id,2,new(Journal,"J0",day,"Fee",Account:"A",Offset:"B",Amount:1));
        b=await db.Book(id,3,new(Customer,"C0",day,"Client"));
        b=await db.Book(id,4,new(Vendor,"V0",day,"Supplier"));
        // Replicate three valid synthetic payloads to isolate read cost from command validation.
        using(var connection=LocalDatabase.Open(FileName))
        {
            using var tx=connection.BeginTransaction();
            var q=new Query(tx);
            var revision=b.Revision;
            for(int i=1;i<100000;i++)
                foreach(var template in b.Events.Skip(2).Take(i<5000?3:1))
                {
                    var entry=template with {Input=template.Input with {Number=template.Input.Number[..1]+i}};
                    q.Write("INSERT INTO Books VALUES($0,$1,$2,$3,$4)",id,++revision,session.User,entry.At,JsonSerializer.Serialize(entry));
                }
            tx.Commit();
        }
        var watch=Stopwatch.StartNew();
        var read=await db.Book(id);
        var replay=watch.Elapsed.TotalMilliseconds;
        Assert.Equal(110002,read.Revision);
        Assert.Equal(100000,read.Report(Statement.TrialBalance,day,day)[^1].Debit);
        Assert.Equal(5001,read.Report(Statement.CustomerBalances,day,day).Length);
        Assert.Equal(5001,read.Report(Statement.VendorBalances,day,day).Length);
        var report=watch.Elapsed.TotalMilliseconds-replay;
        watch.Restart();
        await db.Rebuild(id);
        output.WriteLine($"Rebuild {watch.Elapsed.TotalMilliseconds:F2} ms");
        watch.Restart();
        await db.Append(id,read.Revision,new(Journal,"Next",day,"Fee",Account:"A",Offset:"B",Amount:2));
        var append=watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        var path=await db.BackupAsync();
        var backup=watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        await db.RestoreAsync(path,(await db.VerifyAsync(path)).Sha256);
        var restore=watch.Elapsed.TotalMilliseconds;
        Assert.True(await db.Login("owner",secret));
        Assert.Equal(100002,(await db.Book(id)).Report(Statement.TrialBalance,day,day)[^1].Credit);
        Assert.Empty(await db.Diagnose(id));
        using(var connection=LocalDatabase.Open(FileName))
        using(var tx=connection.BeginTransaction())
        {
            var q=new Query(tx);
            var raw=new Dictionary<string,decimal>();
            q.Scan("SELECT Payload FROM Books WHERE Company=$0 ORDER BY Revision",r=>{
                using var data=JsonDocument.Parse(r.GetString(0));
                foreach(var leg in data.RootElement.GetProperty("Legs").EnumerateArray())
                {
                    var account=leg.GetProperty("Account").GetString()!;
                    raw[account]=raw.GetValueOrDefault(account)+leg.GetProperty("Signed").GetDecimal();
                }
            },id);
            Assert.Equal(100002m,raw["A"]);
            Assert.Equal(-100002m,raw["B"]);
            var stored=q.Read("SELECT Account,Amount FROM Totals WHERE Company=$0",r=>
                (r.GetString(0),decimal.Parse(r.GetString(1),System.Globalization.CultureInfo.InvariantCulture)),id);
            Assert.Equal(raw.Count,stored.Length);
            foreach(var (key,value) in stored) Assert.Equal(raw[key],value);
        }
        watch.Restart();
        var snapshot=await db.Book(id,read.Revision+1,new(Journal,"Compat",day,"Fee",Account:"A",Offset:"B",Amount:2));
        output.WriteLine($"Compatibility append {watch.Elapsed.TotalMilliseconds:F2} ms");
        Assert.Equal(read.Revision+2,snapshot.Revision);
        output.WriteLine($"M7 volume replay {replay:F2} reports {report:F2} append {append:F2} backup {backup:F2} verify+restore {restore:F2} ms");
    }
}
