using BookVault.Application;
using BookVault.Infrastructure;
using Microsoft.Data.Sqlite;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using BookVault.Desktop;
using static BookVault.Application.Work;
using static BookVault.Application.Statement;

public sealed partial class IdentityTests
{
    [Fact]
    public async Task IntegratedBooks()
    {
        var db=await Start();
        var id=(await db.Current())!.Company;
        var day=new DateOnly(2026,1,1);
        var b=await db.Book(id);
        async Task Save(Command c)=>b=await db.Book(id,b.Revision,c);
        async Task Reject(Command c)
        {
            await Assert.ThrowsAsync<ArgumentException>(()=>Save(c));
            Assert.Equal(b.Revision,(await db.Book(id)).Revision);
        }
        Figure[] Rows(Statement s)=>b.Report(s,day,day);
        foreach(var (code,type) in new[]{("Bank","Asset"),("AR","Asset"),("ITC","Asset"),("AP","Liability"),
            ("GST","Liability"),("Capital","Equity"),("Sales","Income"),("Rent","Expense")})
            await Save(new(Account,code,day,code,type,"General"));
        await Save(new(Account,"Sub",day,"Petty","Asset","General","Bank"));
        await Reject(new(Account,"Bank",day,"Loop","Asset","General","Sub"));
        await Save(new(Account,"Sub",day,"Petty","Asset","General","Bank",true));
        await Save(new(Customer,"C",day,"Customer",Limit:200));
        await Save(new(Customer,"C",day,"Renamed",Contacts:"A; B",Limit:300));
        await Save(new(Vendor,"V",day,"Vendor"));
        await Save(new(Tax,"G",day,Class:"GST",Account:"GST",Offset:"ITC",Amount:5));
        await Save(new(Opening,"O",day,"Initial",Account:"Bank",Offset:"Capital",Amount:500));
        var watch=Stopwatch.StartNew();
        await Save(new(Invoice,"I",day,Party:"C",Account:"AR",Due:day,Lines:[
            new("Service","Sales",2,55,10,"G"),new("Exempt","Sales",1,20)]));
        await Save(new(Bill,"B",day,Party:"V",Account:"AP",Due:day,Reference:"001",
            Lines:[new("Lease","Rent",1,52.50m,0,"G",true)]));
        Assert.Equal(0,Rows(ProfitAndLoss).Last().Balance);
        foreach(var n in new[]{"I","B"})
        {
            await Reject(new(Post,n,day));
            await Save(new(Approve,n,day));
            await Save(new(Post,n,day));
            await Reject(new(Post,n,day));
        }
        output.WriteLine($"M6 two drafts through posting including four denials and verification reads {watch.Elapsed.TotalMilliseconds:F2} ms");
        await Reject(new(Journal,"Bad",day,"Control",Account:"AR",Offset:"Bank",Amount:1));
        var invoice=Output.Invoice(b,"Synthetic","I");
        Assert.Contains("Subtotal 120",invoice);
        Assert.Contains("Total 125",invoice);
        Assert.StartsWith("%PDF-1.4",System.Text.Encoding.Latin1.GetString(Output.Pdf(invoice)));
        Assert.Contains("677.5",Output.Rows("Trial",Rows(TrialBalance),true));
        Assert.Contains(Rows(Taxes),r=>r.Description.StartsWith("Output") && r.Balance==5);
        Assert.Contains(Rows(Taxes),r=>r.Description.StartsWith("Purchase") && r.Balance==2.5m);
        Assert.Equal(125,Rows(Receivables).Last().Balance);
        Assert.Equal(52.5m,Rows(Payables).Last().Balance);
        Assert.Equal(70,Rows(ProfitAndLoss).Last().Balance);
        Assert.Equal(627.5m,Rows(BalanceSheet)[^2].Balance);
        Assert.Equal(627.5m,Rows(BalanceSheet)[^1].Balance);
        Assert.Equal((677.5m,677.5m),(Rows(TrialBalance)[^1].Debit,Rows(TrialBalance)[^1].Credit));
        await Save(new(Payment,"P",day,Reference:"I",Account:"Bank",Amount:25));
        await Save(new(Payment,"Q",day,Reference:"B",Account:"Bank",Amount:10));
        Assert.Equal(100,Rows(CustomerBalances).Last().Balance);
        Assert.Equal(42.5m,Rows(VendorBalances).Last().Balance);
        await Reject(new(Payment,"X",day,Reference:"I",Account:"Bank",Amount:101));
        await Save(new(Reverse,"R",day,"Correction",Reference:"P"));
        await Save(new(Credit,"CN",day,Reference:"I",Amount:25));
        await Save(new(Credit,"VC",day,Reference:"B",Amount:10.5m));
        await Save(new(Reverse,"RC",day,"Incorrect",Reference:"CN"));
        await Save(new(Credit,"CN2",day,Reference:"I",Amount:25));
        await Save(new(Payment,"S",day,Reference:"I",Account:"Bank",Amount:100));
        await Save(new(Payment,"T",day,Reference:"B",Account:"Bank",Amount:32));
        Assert.Equal(0,Rows(CustomerBalances).Last().Balance);
        Assert.Equal(0,Rows(VendorBalances).Last().Balance);
        Assert.Equal(56,Rows(ProfitAndLoss).Last().Balance);
        Assert.Equal(558,b.Report(AccountTransactions,day.AddDays(1),day.AddDays(2),"Bank").Last().Opening);
        await Save(new(Tax,"PST",day,Class:"PST",Amount:7,Account:"GST",Offset:"Rent"));
        await Save(new(Tax,"H",day,Class:"HST",Amount:13,Account:"GST",Offset:"ITC"));
        await Save(new(Tax,"G",day.AddDays(1),Class:"GST",Amount:6,Account:"GST",Offset:"ITC"));
        var order=new Command(Invoice,"Multi",day,Party:"C",Account:"AR",Due:day.AddDays(2),
            Lines:[new("Parts","Sales",1,112,0,"G,PST",true),new("Labour","Sales",1,100,0,"H")]);
        await Save(order);
        Assert.Equal(225,b.Events.Last().Total);
        Assert.Equal(new decimal[]{5,7,13},b.Events.Last().Taxes.Select(t=>t.Value));
        await Save(order with {Number="Later",Date=day.AddDays(1),Lines=[new("Item","Sales",1,100,0,"G")]});
        Assert.Equal(106,b.Events.Last().Total);
        await Save(new(Close,"End",day));
        Assert.Empty(await db.Diagnose(id));
        await Reject(new(Reverse,"No",day,"Reason",Reference:"S"));
        using(var connection=new SqliteConnection("Data Source="+FileName+";Pooling=False"))
        {
            connection.Open();
            Assert.Throws<SqliteException>(()=>LocalDatabase.Scalar(connection,"DELETE FROM Books"));
            Assert.Throws<SqliteException>(()=>LocalDatabase.Scalar(connection,"UPDATE Books SET At=0"));
        }
        var copy=await db.BackupAsync();
        await db.RestoreAsync(copy,(await db.VerifyAsync(copy)).Sha256);
        Assert.True(await db.Login("owner",secret));
        Assert.Equal(Rows(TrialBalance),(await db.Book(id)).Report(TrialBalance,day,day));
    }

    [Fact]
    public async Task BooksAccessAndRace()
    {
        var db=await Start();
        var id=(await db.Current())!.Company;
        var other=(await db.CreateAsync(Profile with {Name="Other",Country="CA",Currency="CAD"})).Id;
        var role=(await db.Roles(id)).Single(r=>r.Name=="Standard User");
        await db.Create(id,"clerk","Clerk",null,second,role.Id);
        var clerk=Open();
        await clerk.InitializeAsync();
        Assert.True(await clerk.Login("clerk",second));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>clerk.Book(other));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>clerk.Diagnose(other));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>clerk.Rebuild(other));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>clerk.Append(id,0,new(VoidStatement,"V",new(2026,1,1),"Denied",Reference:"S")));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>clerk.Book(id));
        var c=new Command(Customer,"C",new(2026,1,1),"One");
        await Assert.ThrowsAsync<InvalidOperationException>(()=>clerk.Book(id,0,c));
        var owner=Open();
        await owner.InitializeAsync();
        Assert.True(await owner.Login("owner",secret));
        var race=new[]{owner.Book(id,0,c),db.Book(id,0,c)};
        var failure=await Record.ExceptionAsync(()=>Task.WhenAll(race));
        Assert.True(failure is ArgumentException or StorageException {InnerException:System.IO.IOException});
        await Assert.Single(race,task=>task.IsCompletedSuccessfully);
        await Assert.ThrowsAsync<ArgumentException>(()=>db.Book(id,0,c));
        Assert.Single((await db.Book(id)).Events);
        await db.Book(id,1,new(Account,"A",c.Date,"Cash","Asset","General"));
        await db.Book(id,2,new(Account,"B",c.Date,"Sales","Income","General"));
        var posts=Enumerable.Range(0,8).Select(_=>db.Append(id,3,new(Journal,"",c.Date,"Race",Account:"A",Offset:"B",Amount:1))).ToArray();
        await Assert.ThrowsAsync<ArgumentException>(()=>Task.WhenAll(posts));
        await Assert.Single(posts,p=>p.IsCompletedSuccessfully);
        Assert.Empty(await db.Diagnose(id));
        await db.Switch(other);
        Assert.Empty((await db.Book(other)).Events);
    }

    [Fact]
    public async Task UpgradeFromBooks()
    {
        var db=await Start();
        var id=(await db.Current())!.Company;
        var day=new DateOnly(2026,1,1);
        await db.Book(id,0,new(Customer,"Legacy",day,"Preserved",Contacts:"A;B"));
        using(var conn=LocalDatabase.Open(FileName))
        {
            // Restore the exact M6 catalog on this disposable test fixture only.
            LocalDatabase.Scalar(conn,"""
                DROP INDEX BookControl; DROP INDEX BookNumber; DROP INDEX BookParty;
                DROP INDEX BookDocument; DROP INDEX BookKind; DROP TABLE Totals; DROP TABLE Projected;
                DELETE FROM __EFMigrationsHistory WHERE MigrationId='20261230000800_Scale';
                """);
        }
        var fresh=Open();
        Assert.Equal(ScaleMigration.Id,(await fresh.InitializeAsync()).Schema);
        Assert.True(await fresh.Login("owner",secret));
        Assert.Equal("A;B",(await fresh.Book(id)).Events.Single().Input.Contacts);
        Assert.Empty((await fresh.Book(id)).ProjectionIssues);
        Assert.Empty(await fresh.Diagnose(id));
    }

    [Fact]
    public async Task UpgradeFromReference()
    {
        using(var connection=LocalDatabase.Open(FileName,SqliteOpenMode.ReadWriteCreate))
        using(var context=LocalDatabase.Context(connection))
        {
            context.GetService<IMigrator>().Migrate(ReferenceMigration.Id);
            context.Add(new CompanyRow{Id=Guid.NewGuid(),Version=1,Profile=Profile,Created=DateTime.UtcNow,Modified=DateTime.UtcNow});
            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync("""
                INSERT INTO Users(Id,Login,Display,Digest,Created,Modified,Changed,Stamp) VALUES('a','a','a','x',1,1,1,'a');
                INSERT INTO ReferenceEvents SELECT Id,'fixture',1,'a',1,'{{}}' FROM Companies;
                """);
        }
        var db=Open();
        Assert.Equal(ScaleMigration.Id,(await db.InitializeAsync()).Schema);
        using var reopened=LocalDatabase.Open(FileName);
        Assert.Equal("fixture",LocalDatabase.Scalar(reopened,"SELECT Run FROM ReferenceEvents"));
        Assert.Equal(0L,LocalDatabase.Scalar(reopened,"SELECT count(*) FROM Books"));
    }

    [Fact]
    public void ProjectionLoad()
    {
        var d=new DateOnly(2026,1,1);
        Entry E(Command c,params Leg[] legs)=>new(c,Guid.Empty,0,legs,[],0,"","",0,null);
        var list=new List<Entry>{E(new(Account,"A",d,"Bank","Asset")),E(new(Account,"B",d,"Sales","Income"))};
        for(int i=0;i<10000;i++)
        {
            list.Add(E(new(Customer,"C"+i,d,"Client")));
            list.Add(E(new(Vendor,"V"+i,d,"Supplier")));
            list.Add(E(new(Journal,"J"+i,d),new Leg("A",1,""),new Leg("B",-1,"")));
        }
        var b=new Books("CAD",list.ToArray());
        long start=GC.GetAllocatedBytesForCurrentThread();
        var watch=Stopwatch.StartNew();
        Assert.Equal(10001,b.Report(Customers,d,d).Length);
        Assert.Equal(10001,b.Report(Vendors,d,d).Length);
        Assert.Equal(20002,b.Report(GeneralLedger,d,d).Length);
        Assert.Equal(10000,b.Report(ProfitAndLoss,d,d).Last().Balance);
        output.WriteLine($"M6 projections {watch.Elapsed.TotalMilliseconds:F2} ms, {GC.GetAllocatedBytesForCurrentThread()-start} bytes allocated");
    }
}
