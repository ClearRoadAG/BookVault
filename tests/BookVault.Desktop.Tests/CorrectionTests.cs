using BookVault.Application;
using BookVault.Infrastructure;
using System.IO;
using static BookVault.Application.Work;

public sealed partial class IdentityTests
{
    [Fact]
    public async Task CorrectStatementWithoutRewritingHistory()
    {
        var db=await Start();
        var session=(await db.Current())!;
        var id=session.Company;
        var d=new DateOnly(2026,1,1);
        var later=d.AddDays(1);
        int revision=0;
        async Task Save(Command c)
        {
            await db.Append(id,revision,c);
            revision++;
        }
        Task Reject(Command c)=>Assert.ThrowsAsync<ArgumentException>(()=>Save(c));
        await Save(new(Account,"A",d,"Cash","Asset","Bank"));
        await Save(new(Account,"B",d,"Fees","Income","Service"));
        await Save(new(Bank,"BA",d,"Bank",Account:"A"));
        await Save(new(Journal,"J",d,"Deposit",Account:"A",Offset:"B",Amount:5));
        var import=new Command(ImportBank,"S",d,Account:"A",Rows:[new("X",d,5)],Amount:5);
        var match=new Command(MatchBank,"M",d,Reference:"S",Parent:"X");
        await Save(import);
        await Save(match);
        await Save(new(CompleteBank,"F",d,Reference:"S"));
        var before=(await db.Book(id)).Report(Statement.Reconciliations,default,d);
        var cancel=new Command(VoidStatement,"V",later,"Incorrect source",Reference:"S");
        var accountant=(await db.Roles(id)).Single(r=>r.Name=="Accountant");
        await db.Create(id,"reader","Reader",null,second,accountant.Id);
        var reader=Open();
        await reader.InitializeAsync();
        Assert.True(await reader.Login("reader",second));
        Assert.Equal(revision,(await reader.Book(id)).Revision);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>reader.Append(id,revision,cancel));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>reader.Rebuild(id));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>reader.BackupAsync());
        await Reject(cancel with {Name=" "});
        await Save(cancel);
        await Reject(cancel with {Number="VV"});
        await Reject(match with {Number="MM"});
        var snapshot=await db.Book(id);
        Assert.Equal(5,Assert.Single(snapshot.Report(Statement.Unmatched,default,later)).Balance);
        Assert.Equal(session.User,snapshot.Events.Last().Actor);
        await Save(import with {Number="T"});
        Assert.Equal(before,(await db.Book(id)).Report(Statement.Reconciliations,default,d));
        Assert.Empty((await db.Book(id)).Report(Statement.Unmatched,default,d));
        await Reject(match with {Number="N",Reference="T"});
        await Save(match with {Number="N",Reference="T",Date=later,Amount=2,Offset="J"});
        await Save(cancel with {Number="W",Reference="T"});
        await Reject(new(UndoMatch,"U",later,"Wrong",Reference:"N"));
        await Save(import with {Number="R"});
        await Save(match with {Number="P",Reference="R",Date=later});
        await Save(new(CompleteBank,"G",later,Reference:"R"));
        await Reject(import with {Number="Q",Date=later,Limit=5,Amount=10,Rows=[new("x",later,5)]});
        await Save(import with {Number="Q",Date=later,Limit=5,Amount=10,Rows=[new("Y",later,5)]});
        await Reject(cancel with {Number="Z",Reference="R"});
        await Save(new(Close,"C",later));
        await Reject(cancel with {Number="Z",Reference="Q",Date=later.AddDays(1)});
        Assert.Empty(await db.Diagnose(id));
    }

    [Fact]
    public async Task RecoveryBoundaries()
    {
        var db=await Start();
        var id=(await db.Current())!.Company;
        var d=new DateOnly(2026,1,1);
        await db.Append(id,0,new(Account,"A",d,"Cash","Asset","Bank"));
        await db.Append(id,1,new(Account,"B",d,"Fees","Income","Service"));
        string good;
        using(var c=LocalDatabase.Open(FileName))
        {
            Assert.Equal("wal",LocalDatabase.Scalar(c,"PRAGMA journal_mode=WAL"));
            LocalDatabase.Scalar(c,"BEGIN; SELECT count(*) FROM Books");
            await db.Append(id,2,new(Journal,"J",d,"Deposit",Account:"A",Offset:"B",Amount:3.57m));
            Assert.True(new FileInfo(FileName+"-wal").Length>0);
            Assert.Equal(2L,LocalDatabase.Scalar(c,"SELECT count(*) FROM Books"));
            good=await db.BackupAsync();
            LocalDatabase.Scalar(c,"ROLLBACK");
            LocalDatabase.Scalar(c,"UPDATE Totals SET Amount='99'");
        }
        await Assert.ThrowsAsync<StorageException>(()=>db.BackupAsync());
        Assert.Empty(root.GetFiles("*.partial*"));
        var bad=await db.BackupAsync(BackupReason.BeforeRestore);
        string Hash()=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(bad)));
        var hash=Hash();
        await Assert.ThrowsAsync<StorageException>(()=>db.VerifyAsync(bad));
        await db.Rebuild(id);
        await Assert.ThrowsAsync<StorageException>(()=>db.RestoreAsync(bad,hash));
        Assert.Equal(hash,Hash());
        Assert.Empty(await db.Diagnose(id));
        if(Environment.GetEnvironmentVariable("BV_TEST_PYTHON") is string python)
        {
            async Task Interrupt(string from,string to)
            {
                var start=new System.Diagnostics.ProcessStartInfo(python){UseShellExecute=false,CreateNoWindow=true};
                start.ArgumentList.Add("-I");
                start.ArgumentList.Add("-c");
                start.ArgumentList.Add("""
                    import os, sqlite3, sys
                    src=sqlite3.connect(sys.argv[1])
                    dst=sqlite3.connect(sys.argv[2])
                    dst.execute("pragma cache_size=1")
                    def stop(status,remaining,total):
                        if status==0 and 0<remaining<total//2: os._exit(72)
                    src.backup(dst,pages=1,progress=stop)
                    """);
                start.ArgumentList.Add(from);
                start.ArgumentList.Add(to);
                using var child=System.Diagnostics.Process.Start(start)!;
                await child.WaitForExitAsync();
                Assert.Equal(72,child.ExitCode);
            }
            await db.Append(id,3,new(Journal,"J2",d,"Later",Account:"A",Offset:"B",Amount:1));
            await Interrupt(FileName,good+".incomplete.partial");
            await Interrupt(good,FileName);
            Assert.Equal(4,(await db.Book(id)).Revision);
            Assert.Empty(await db.Diagnose(id));
        }
        var partial=good+".partial";
        File.Copy(good,partial);
        File.Copy(good+".json",partial+".json");
        await Assert.ThrowsAsync<StorageException>(()=>db.VerifyAsync(partial));
        var confirmed=(await db.VerifyAsync(good)).Sha256;
        await Assert.ThrowsAsync<StorageException>(()=>db.RestoreAsync(partial,confirmed));
        var fresh=FileName+".new";
        var other=new LocalDatabase(fresh,root.FullName);
        File.WriteAllText(fresh+"-wal","interrupted");
        await Assert.ThrowsAsync<StorageException>(()=>other.RestoreAsync(good,confirmed));
        Assert.False(File.Exists(fresh));
        File.Move(fresh+"-wal",fresh+".quarantine");
        await other.RestoreAsync(good,confirmed);
        Assert.True(await other.Login("owner",secret));
        Assert.Equal(3.57m,(await other.Book(id)).Report(Statement.TrialBalance,default,d)[^1].Debit);
        Assert.Empty(await other.Diagnose(id));
        Assert.Equal(confirmed,(await db.VerifyAsync(good)).Sha256);
    }
}
