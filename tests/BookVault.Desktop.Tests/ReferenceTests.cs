using BookVault.Application;
using BookVault.Infrastructure;
using System.Diagnostics;
using static BookVault.Application.SalesStep;

public sealed partial class IdentityTests
{
    [Fact]
    public async Task ReferenceOracle()
    {
        var db = await Start();
        var company = (await db.Current())!.Company;
        Task<SalesSnapshot> Do(int version, SalesStep step, string id="", decimal amount=0, string detail="") =>
            db.Sales(company,"A",version,new(step,id,amount,detail));
        var watch = Stopwatch.StartNew();
        await Do(0,SalesStep.Open);
        var draft = await Do(1,Draft,"C",120);
        Assert.Equal(0,draft.Revenue);
        var issued = await Do(2,Issue);
        Assert.Equal(issued.Invoice,(await Do(2,Issue)).Invoice);
        Assert.Single(issued.History,e=>e.Value>0);
        var partial = await Do(3,Receive,"R1",70);
        Assert.Equal((50m,50m),(partial.StatementDue,partial.Receivable));
        await Do(4,Receive,"R2",50);
        Assert.NotEmpty((await Do(5,Match,"bad",120,"R1=70")).Exceptions);
        await Do(6,Match,"good",120,"R1=70,R2=50");
        var result = await Do(6,Match,"good",120,"R1=70,R2=50");
        output.WriteLine($"Nine calls including replay {watch.Elapsed.TotalMilliseconds:F2} ms");
        Assert.Equal((120m,120m,0m,2,7),(result.Bank,result.Revenue,result.Receivable,result.Matches,result.Revision));
        Assert.Equal(0m,result.Difference);
        Assert.Empty(result.Exceptions);
        await Do(7,Close);
        await Assert.ThrowsAsync<ArgumentException>(()=>Do(8,Match,"new",120,"R1=70,R2=50"));
        await db.CheckAsync();
        var copy = await db.BackupAsync();
        await db.RestoreAsync(copy,(await db.VerifyAsync(copy)).Sha256);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>Do(0,Read));
        Assert.True(await db.Login("owner",secret));
        var restored = await Do(0,Read);
        Assert.Equal(result.History,restored.History.Take(7));
        Assert.Equal((120m,120m,0m,2),(restored.Bank,restored.Revenue,restored.Receivable,restored.Matches));
        Assert.True(await db.Allowed(company,"company.manage"));
    }

    [Fact]
    public async Task ReferenceClerkAndSupervisor()
    {
        var db = await Start();
        var a = (await db.Current())!.Company;
        var role = (await db.Roles(a)).Single(r=>r.Name=="Standard User");
        await db.Create(a,"clerk","Clerk",null,second,role.Id);
        await db.Sales(a,"B",0,new(SalesStep.Open));
        var clerk = Open();
        await clerk.InitializeAsync();
        Assert.True(await clerk.Login("clerk",second));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>clerk.Sales(Guid.NewGuid(),"B",0,new(Read)));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>clerk.Sales(Guid.NewGuid(),"B",1,new(Draft,"C",120)));
        await Assert.ThrowsAsync<ArgumentException>(()=>clerk.Sales(a,"B",1,new(Draft,"C",120.001m)));
        await clerk.Sales(a,"B",1,new(Draft,"C",120));
        await clerk.Sales(a,"B",2,new(Issue));
        await clerk.Sales(a,"B",3,new(Receive,"first",70));
        await Assert.ThrowsAsync<ArgumentException>(()=>clerk.Sales(a,"B",3,new(Receive,"last",50)));
        await Assert.ThrowsAsync<ArgumentException>(()=>clerk.Sales(a,"B",4,new(Receive,"first",50)));
        await Assert.ThrowsAsync<ArgumentException>(()=>clerk.Sales(a,"B",4,new(Receive,"last",50.01m)));
        await clerk.Sales(a,"B",4,new(Receive,"last",50));
        var reverse = new SalesRequest(Reverse,"last",0,"correction");
        await Assert.ThrowsAsync<InvalidOperationException>(()=>clerk.Sales(a,"B",5,reverse));
        await Assert.ThrowsAsync<ArgumentException>(()=>db.Sales(a,"B",5,reverse with {Detail=""}));
        var state = await db.Sales(a,"B",5,reverse);
        Assert.Equal((70m,50m,50m,6),(state.Bank,state.Receivable,state.StatementDue,state.Revision));
        Assert.Equal("correction",state.History.Last().Request.Detail);
        await clerk.Sales(a,"B",6,new(Receive,"third",25.01m));
        await clerk.Sales(a,"B",7,new(Receive,"fourth",24.99m));
        await Assert.ThrowsAsync<ArgumentException>(()=>clerk.Sales(a,"B",8,new(Match,"bad",120,"third=25.01,third=25.01")));
        Assert.Equal(3,(await clerk.Sales(a,"B",8,new(Match,"ok",120,"first=70,third=25.01,fourth=24.99"))).Matches);
        await Assert.ThrowsAsync<ArgumentException>(()=>db.Sales(a,"B",9,reverse with {Reference="first"}));
    }
}
