using BookVault.Application;
using BookVault.Infrastructure;
using static BookVault.Application.Work;

public sealed partial class IdentityTests
{
    [Fact]
    public void PdfPagination()
    {
        var text=string.Join("\n",Enumerable.Repeat(new string('W',141),49));
        var pdf=System.Text.Encoding.Latin1.GetString(BookVault.Desktop.Output.Pdf(text));
        Assert.Equal(3,pdf.Split("/Type /Page ").Length-1);
        Assert.Equal(98,pdf.Split(" Tj T*").Length-1);
        Assert.EndsWith("%%EOF\n",pdf);
        Assert.Throws<ArgumentException>(()=>BookVault.Desktop.Output.Pdf("\u4e2d"));
    }

    [Fact]
    public async Task ClearingAndRecovery()
    {
        var db=await Start();
        var id=(await db.Current())!.Company;
        var day=new DateOnly(2026,1,1);
        int revision=0;
        async Task<Entry> Save(Command c)
        {
            var entry=await db.Append(id,revision,c);
            revision++;
            return entry;
        }
        Task Reject(Command c)=>Assert.ThrowsAsync<ArgumentException>(()=>Save(c));
        await Save(new(Account,"A",day,"Bank","Asset","Cash"));
        await Save(new(Account,"E",day,"Fees","Expense","Expenses"));
        await Save(new(Bank,"BA",day,"Synthetic bank",Account:"A"));
        await Save(new(Series,"S",day,"GL-","Journal"));
        var adjustment=new Command(Journal,"",day,"Bank fee",Account:"E",Offset:"A",Amount:10);
        var number=(await Save(adjustment)).Input.Number;
        Assert.StartsWith("GL-",number);
        await Reject(adjustment with {Number=number});
        await Save(adjustment with {Number="ADJ",Amount=2});
        var csv="id,date,amount\nX,2026-01-01,-10.00\nY,2026-01-01,-2";
        Assert.Throws<FormatException>(()=>Clearing.ParseRows(csv+",bogus"));
        var import=new Command(ImportBank,"ST",day,Account:"A",Amount:-12,Rows:Clearing.ParseRows(csv));
        await Save(import);
        await Reject(import with {Number="ST2"});
        var match=new Command(MatchBank,"M",day,Parent:"X",Reference:"ST",Offset:number,Amount:-4);
        await Save(match);
        await Save(new(UndoMatch,"UNDO",day,"Wrong allocation",Reference:"M"));
        await Assert.ThrowsAsync<ArgumentException>(()=>Save(new(UndoMatch,"UNDO2",day,"Repeat",Reference:"M")));
        await Save(match with {Number="M1"});
        await Reject(match with {Number="M2",Amount=-7});
        var finish=new Command(CompleteBank,"",day,Reference:"ST");
        await Reject(finish);
        await Save(match with {Number="M2",Amount=-6});
        await Save(match with {Number="M3",Parent="Y",Offset="",Amount=0});
        await Save(finish);
        await Reject(finish);
        Assert.Empty((await db.Book(id)).Report(Statement.Unmatched,default,day));
        Assert.Empty(await db.Diagnose(id));
        using(var conn=LocalDatabase.Open(FileName))
            LocalDatabase.Scalar(conn,"UPDATE Totals SET Amount='777'");
        Assert.Contains("Balance A",await db.Diagnose(id));
        Assert.Contains("Balance A",await db.Diagnose(id));
        Assert.Contains("Balance A",(await db.Book(id)).ProjectionIssues);
        await db.Rebuild(id);
        Assert.Empty((await db.Book(id)).ProjectionIssues);
        Assert.Empty(await db.Diagnose(id));
        if(Environment.GetEnvironmentVariable("BV_TEST_PYTHON") is string python)
        {
            // A disposable process exits with no SQLite close or transaction disposal.
            var start=new System.Diagnostics.ProcessStartInfo(python){UseShellExecute=false,CreateNoWindow=true};
            start.ArgumentList.Add("-I");
            start.ArgumentList.Add("-c");
            start.ArgumentList.Add("""
                import sqlite3,sys,os
                db=sqlite3.connect(sys.argv[1])
                db.execute("PRAGMA cache_size=1")
                db.execute("BEGIN IMMEDIATE")
                db.execute("INSERT INTO Books SELECT Company,Revision+100,Actor,At,Payload FROM Books")
                db.execute("UPDATE Totals SET Amount='11'")
                os._exit(71)
                """);
            start.ArgumentList.Add(FileName);
            using var child=System.Diagnostics.Process.Start(start)!;
            await child.WaitForExitAsync();
            Assert.Equal(71,child.ExitCode);
            Assert.Equal(revision,(await db.Book(id)).Revision);
            Assert.Empty(await db.Diagnose(id));
        }
        for(int run=0;run<2;run++)
        {
            var path=await db.BackupAsync();
            var hash=(await db.VerifyAsync(path)).Sha256;
            using(var conn=LocalDatabase.Open(FileName))
                LocalDatabase.Scalar(conn,"BEGIN IMMEDIATE; INSERT INTO Books SELECT Company,Revision+100,Actor,At,Payload FROM Books; UPDATE Totals SET Amount='11';");
            Assert.Equal(revision,(await db.Book(id)).Revision);
            Assert.Empty(await db.Diagnose(id));
            await db.RestoreAsync(path,hash);
            Assert.True(await db.Login("owner",secret));
            Assert.Empty(await db.Diagnose(id));
            using(var file=System.IO.File.OpenWrite(path)) file.SetLength(100);
            await Assert.ThrowsAsync<StorageException>(()=>db.VerifyAsync(path));
        }
        var good=await db.BackupAsync();
        var verified=await db.VerifyAsync(good);
        using(var file=System.IO.File.OpenWrite(FileName)) file.SetLength(100);
        await Assert.ThrowsAsync<StorageException>(()=>Open().InitializeAsync());
        System.IO.File.Move(FileName,FileName+".quarantine");
        var recovered=Open();
        await recovered.RestoreAsync(good,verified.Sha256);
        Assert.True(await recovered.Login("owner",secret));
        Assert.Empty(await recovered.Diagnose(id));
    }

    [Fact]
    public async Task MastersRateChangeAndSettlement()
    {
        var db=await Start();
        var id=(await db.CreateAsync(Profile with {Name="Canada",Country="CA",Currency="CAD"})).Id;
        await db.Switch(id);
        var day=new DateOnly(2025,3,31);
        int revision=0;
        async Task<Entry> Save(Command c)
        {
            var entry=await db.Append(id,revision,c);
            revision++;
            return entry;
        }
        foreach(var (n,k) in new[]{("B","Asset"),("R","Asset"),("T","Liability"),("S","Income")})
            await Save(new(Account,n,day,n,k,"General"));
        var party=new Command(Customer,"",day,"North",Registration:"test",Terms:30,
            BillTo:new("One","Halifax","NS","B0X","CA"),ShipTo:new("Two","Halifax","NS","B0X","CA"),
            People:[new("First","x@example.invalid","","Email"),new("Other","","123","Phone")]);
        var key=(await Save(party)).Input.Number;
        await Assert.ThrowsAsync<ArgumentException>(()=>Save(party));
        await Save(party with {Registration="second"});
        var book=await db.Book(id);
        Assert.Equal(2,book.Report(Statement.PossibleDuplicates,default,day).Length);
        Assert.Contains("Halifax",book.Report(Statement.Customers,default,day)[0].Description);
        var rate=new Command(Tax,"NS",day,Class:"HST",Account:"T",Offset:"B",Amount:15,Province:"NS");
        await Save(rate);
        await Save(rate with {Date=day.AddDays(1),Amount=14});
        var draft=new Command(Invoice,"",day,Party:key,Account:"R",Due:day.AddDays(30),Lines:[new("Service","S",1,.30m,Taxes:"NS")]);
        await Assert.ThrowsAsync<ArgumentException>(()=>Save(draft with {Province="ON"}));
        draft=draft with {Province="NS"};
        var sale=await Save(draft);
        Assert.Equal(.35m,sale.Total);
        Assert.Equal(.34m,(await Save(draft with {Date=day.AddDays(1)})).Total);
        await Save(new(Approve,sale.Input.Number,day));
        await Save(new(Post,sale.Input.Number,day));
        await Assert.ThrowsAsync<ArgumentException>(()=>Save(new(Post,sale.Input.Number,day)));
        await Save(new(Payment,"",day,Reference:sale.Input.Number,Account:"B",Amount:.20m));
        await Save(new(Credit,"",day,Reference:sale.Input.Number,Amount:.15m));
        Assert.Empty(await db.Diagnose(id));
        Assert.Single((await db.Book(id)).Report(Statement.TaxSummary,default,day));
    }
}
