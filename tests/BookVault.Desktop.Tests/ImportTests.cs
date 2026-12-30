using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Text;
using BookVault.Application;
using BookVault.Infrastructure;
using Xunit.Abstractions;

public sealed partial class IdentityTests
{
    string Sample(string ext,string content){
        var path=Path.Combine(root.FullName,"fixture."+ext);
        File.WriteAllText(path,content,new UTF8Encoding(true));
        return path;
    }
    sealed class Interrupt(CancellationTokenSource cancel):IProgress<int>{
        public void Report(int value)=>cancel.Cancel();
    }
    [Fact]
    public async Task HistoricalRoundTrip(){
        var db=await Start();
        var a=(await db.Current())!.Company;
        var path=Sample("csv","Key;Date;Amount;Currency;Account;Name;Opening;Closing;Role\n1;31/12/1999;1,234500;eur;A;\"Co; Ltd\";10;11,234500;Admin\n2;31/12/1999;0;EUR;A;Other;;;Admin");
        var map=new Mapping(Type:"Bank",DateFormat:"dd/MM/yyyy",Separator:",",Columns:new(){["Key"]="Id"});
        await db.Save(a,"Europe",map);
        var p=await db.Inspect(a,path,(await db.Profiles(a))["Europe"]);
        Assert.True(p.Ready);
        Assert.Contains("Unmapped Role",p.Rows[0].Notes);
        Assert.Contains(p.Checks,c=>c.Test=="Bank closing" && c.Status=="Passed");
        Assert.Empty(await db.History(a));
        using var cancel=new CancellationTokenSource();
        await Assert.ThrowsAsync<OperationCanceledException>(()=>db.Confirm(path,p,false,new Interrupt(cancel),cancel.Token));
        Assert.Empty(await db.History(a));
        var fresh=Open(); await fresh.InitializeAsync(); Assert.True(await fresh.Login("owner",secret));
        var session=await fresh.Confirm(path,p,false);
        Assert.All((await fresh.Inspect(a,path,map)).Rows,r=>Assert.Equal("Exact",r.Status));
        await Assert.ThrowsAsync<InvalidDataException>(()=>fresh.Confirm(path,p,true));
        Assert.Single(await fresh.History(a));
        var copy=await fresh.BackupAsync();
        await fresh.RestoreAsync(copy,(await fresh.VerifyAsync(copy)).Sha256);
        Assert.True(await fresh.Login("owner",secret));
        var row=(await fresh.Records(a,session))[0];
        Assert.Equal("1.234500",row.Fields["Amount"]);
        Assert.Equal("1,234500",row.Original["Amount"]);
        Assert.Equal("1999-12-31",row.Fields["Date"]);
        Assert.Equal("EUR",row.Fields["Currency"]);
        Assert.Equal("Co; Ltd",row.Fields["Name"]);
        Assert.Equal(4,(await fresh.Roles(a)).Length);
        Assert.Single(await fresh.Members(a));
    }

    [Fact]
    public async Task ImportGuards(){
        var db=await Start();
        var a=(await db.Current())!.Company;
        var b=(await db.CreateAsync(Profile with{Name="Second"})).Id;
        var path=Sample("csv","Id,Name\n1,Example");
        var p=await db.Inspect(a,path,new(Type:"Customer"));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>db.Inspect(b,path,new()));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>db.History(Guid.Empty));
        await db.Switch(b);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>db.Confirm(path,p,true));
        await db.Switch(a);
        var roles=await db.Roles(a);
        await db.Create(a,"reader","Reader",null,second,roles.Single(x=>x.Name=="Read-only User").Id);
        var other=Open(); await other.InitializeAsync();
        Assert.True(await other.Login("reader",second));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>other.Profiles(a));
        await db.Assign(a,"reader",roles.Single(x=>x.Name=="Company Administrator").Id,true);
        await other.Logout(); Assert.True(await other.Login("reader",second));
        var preview=await other.Inspect(a,path,new(Type:"Vendor"));
        await db.Edit(a,(await db.Members(a,"reader")).Single().Id,"Reader",null,false);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>other.Confirm(path,preview,true));
        await db.Logout();
        await Assert.ThrowsAsync<InvalidOperationException>(()=>db.History(a));
    }

    [Theory]
    [InlineData("qbo",true)]
    [InlineData("ofx",false)]
    [InlineData("ofx",true)]
    [InlineData("qbo",false)]
    public async Task Statements(string ext,bool sgml){
        var db=await Start(); var a=(await db.Current())!.Company;
        string xml="<OFX><BANKMSGSRSV1><STMTTRNRS><STMTRS><CURDEF>USD</CURDEF><BANKACCTFROM><BANKID>21</BANKID><ACCTID>B</ACCTID></BANKACCTFROM><BANKTRANLIST><STMTTRN><TRNTYPE>DEBIT</TRNTYPE><DTPOSTED>20010601120000</DTPOSTED><FITID>42</FITID><TRNAMT>-1.005</TRNAMT><NAME>Example</NAME><MEMO>Goods</MEMO></STMTTRN></BANKTRANLIST><LEDGERBAL><BALAMT>20</BALAMT></LEDGERBAL></STMTRS></STMTTRNRS></BANKMSGSRSV1></OFX>";
        var path=Sample(ext,sgml?"OFXHEADER:100\nVERSION:102\n\n"+System.Text.RegularExpressions.Regex.Replace(xml,@"</(CURDEF|BANKID|ACCTID|TRNTYPE|DTPOSTED|FITID|TRNAMT|NAME|MEMO|BALAMT)>",""):xml);
        var p=await db.Inspect(a,path,new());
        Assert.Equal("42",p.Rows.Single().Fields["Id"]);
        Assert.Equal("20",p.Rows.Single().Fields["Closing"]);
        await db.Confirm(path,p,false);
        Assert.False((await db.Inspect(a,path,new())).Ready);
        await Assert.ThrowsAsync<InvalidDataException>(()=>db.Inspect(a,Sample(ext,"<!DOCTYPE OFX SYSTEM 'file:///bad'>"+xml),new()));
    }
    [Fact]
    public async Task IifGroups(){
        var db=await Start(); var a=(await db.Current())!.Company;
        var lists=string.Concat(new[]{"ACCNT","CUST","VEND","CLASS","INVITEM","EMP"}.Select(t=>$"!{t}\tNAME\n{t}\tExample\n"));
        string groups="!TRNS\tTRNSID\tTRNSTYPE\tDATE\tAMOUNT\tACCNT\n!SPL\tSPLID\tDATE\tAMOUNT\tACCNT\n!ENDTRNS\n";
        foreach(var type in new[]{"GENERAL JOURNAL","INVOICE","PAYMENT","BILL","CHECK","TRANSFER"})
            groups+=$"TRNS\t{type}\t{type}\t20001231\t9.123\tExample\nSPL\tS{type}\t20001231\t-9.123\tExample\nENDTRNS\n";
        var file=Sample("iif",lists+groups);
        var p=await db.Inspect(a,file,new(Currency:"USD"));
        Assert.Equal(18,p.Rows.Length);
        Assert.Equal("TRANSFER",p.Rows.Last().Fields["Parent"]);
        await db.Confirm(file,p,false);
        Assert.False((await db.Inspect(a,Sample("iif","UNKNOWN\tX"),new())).Ready);
        await Assert.ThrowsAsync<InvalidDataException>(()=>db.Inspect(a,Sample("iif","SPL\tX"),new()));
    }

    [Fact]
    public async Task Workbook(){
        var db=await Start(); var a=(await db.Current())!.Company;
        var file=Sample("xlsx","");
        using(var z=new ZipArchive(File.Create(file),ZipArchiveMode.Create)){
            void Part(string path,string text){using var w=new StreamWriter(z.CreateEntry(path).Open());w.Write(text);}
            Part("xl/workbook.xml","<workbook><sheets><sheet name='Zero' id='a'/><sheet name='Selected' id='b'/></sheets></workbook>");
            Part("xl/_rels/workbook.xml.rels","<Relationships><Relationship Id='a' Target='worksheets/1.xml'/><Relationship Id='b' Target='worksheets/2.xml'/></Relationships>");
            Part("xl/worksheets/1.xml","<worksheet/>");
            Part("xl/worksheets/2.xml","<worksheet><sheetData><row r='1'><c r='A1' t='inlineStr'><is><t>Id</t></is></c><c r='B1' t='str'><v>Date</v></c><c r='C1' t='str'><v>Amount</v></c></row><row r='2'/><row r='3'><c r='A3'><v>1</v></c><c r='B3'><v>36526</v></c><c r='C3'><f>1+1</f><v>2.00</v></c></row></sheetData></worksheet>");
        }
        var p=await db.Inspect(a,file,new("Selected","Invoice","USD","Excel1900"));
        Assert.Equal(2,p.Sheets.Length);
        Assert.Equal("2000-01-01",p.Rows.Single().Fields["Date"]);
        await db.Confirm(file,p,false);
        await Assert.ThrowsAsync<InvalidDataException>(()=>db.Inspect(a,Sample("xlsx","PKBAD"),new()));
    }

    [Fact]
    public async Task ReviewControls(){
        var db=await Start(); var a=(await db.Current())!.Company;
        Task<Preview> Check(string data)=>db.Inspect(a,Sample("csv",data),new(Currency:"USD"));
        const string head="Id,Type,Date,Amount,Account,Parent,Debit,Credit\n";
        const string lines="J,Journal,20000101,0,,,,\n1,JournalLine,20000101,,A,J,9,\n2,JournalLine,20000101,,B,J,,";
        Assert.True((await Check(head+lines+"9")).Ready);
        Assert.False((await Check(head+lines+"8")).Ready);
        Assert.False((await Check(head+lines.Replace(",B,J",",B,X")+"9")).Ready);
        Assert.False((await Check("Name\nUnknown")).Ready);
        foreach(var amount in new[]{"0.000000001","1.2.3","","NaN"})
            Assert.False((await Check(head+$"1,Invoice,20000101,{amount},,,,")).Ready);
        Assert.False((await Check(head+"1,Invoice,20000231,1,,,,")).Ready);
        var data=head+"1,Invoice,20000101,1,,,,\n";
        Assert.Equal("Conflict",(await Check(data+"1,Invoice,20000101,2,,,,")).Rows.Last().Status);
        var file=Sample("csv",data+"2,Invoice,20000101,1,,,,");
        var p=await db.Inspect(a,file,new(Currency:"USD"));
        Assert.Equal("Probable",p.Rows.Last().Status);
        await Assert.ThrowsAsync<InvalidDataException>(()=>db.Confirm(file,p,false));
        await db.Confirm(file,p,true);
        await Assert.ThrowsAsync<InvalidDataException>(()=>db.Inspect(a,Sample("csv","A,B\n\"bad"),new()));
    }

    [Fact]
    public async Task ImportMetrics(){
        var db=await Start(); var a=(await db.Current())!.Company;
        foreach(int count in new[]{10,1000,10000})
        for(int run=1;run<=2;run++){
            var path=Sample("csv","Id,Type,Date,Amount,Currency,Reference\n"+string.Join("\n",
                Enumerable.Range(1,count).Select(i=>$"{count}-{run}-{i},Payment,19991231,0.0123,CAD,{count}-{run}-{i}")));
            var before=GC.GetTotalMemory(true);
            var sw=Stopwatch.StartNew();
            var bytes=File.ReadAllBytes(path);
            long read=sw.ElapsedTicks;
            var batch=new Tables().Parse(bytes,new(),default);
            long parse=sw.ElapsedTicks;
            var rows=batch.Rows.Select(r=>NormalizeRows.Map(r,new())).ToArray();
            long map=sw.ElapsedTicks;
            Reconcile.Check(rows);
            long check=sw.ElapsedTicks;
            var p=await db.Inspect(a,path,new());
            long preview=sw.ElapsedTicks;
            await db.Confirm(path,p,false);
            long confirm=sw.ElapsedTicks;
            Assert.False((await db.Inspect(a,path,new())).Ready);
            long repeat=sw.ElapsedTicks;
            string Ms(long ticks)=>TimeSpan.FromSeconds((double)ticks/Stopwatch.Frequency).TotalMilliseconds.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
            output.WriteLine($"M4 | {count} | {run} | {Ms(read)} | {Ms(parse-read)} | {Ms(map-parse)} | {Ms(check-map)} | {Ms(preview-check)} | {Ms(confirm-preview)} | {Ms(repeat-confirm)} | {GC.GetTotalMemory(false)-before} |");
        }
    }
}
