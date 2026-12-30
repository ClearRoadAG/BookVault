namespace BookVault.Application;

public enum Work { Account, Customer, Vendor, Tax, Invoice, Bill, Approve, Post, Payment, Credit, Reverse, Opening, Journal, Close, Series, Bank, ImportBank, MatchBank, CompleteBank, UndoMatch, VoidStatement }
public record Item(string Description, string Account, decimal Quantity, decimal Price, decimal Discount=0, string Taxes="", bool Inclusive=false);
public record Address(string Street,string City,string Region,string Postal,string Country);
public record Contact(string Name,string Email,string Phone,string Preference);
public record BankRow(string Id,DateOnly Date,decimal Amount);
public record Command(Work Action, string Number, DateOnly Date, string Name="", string Class="", string Subtype="",
    string Parent="", bool Inactive=false, string Contacts="", string Billing="", string ShippingOrPayment="",
    string Registration="", int Terms=0, decimal Limit=0, string Party="", DateOnly Due=default,
    string Reference="", string Account="", string Offset="", decimal Amount=0, Item[]? Lines=null,
    Address? BillTo=null, Address? ShipTo=null, Contact[]? People=null, BankRow[]? Rows=null,string Province="");
public record Leg(string Account, decimal Signed, string Detail);
public record Charge(int Line,string Code,string Class,decimal Percent,decimal Value);
public record Entry(Command Input, Guid Actor, long At, Leg[] Legs, Charge[] Taxes, decimal Total,
    string Party, string Document, decimal DueChange, Command? PartySnapshot);
public record Books(string Currency, Entry[] Events)
{
    public string[] ProjectionIssues { get; init; }=[];
    public int Revision => Events.Length;
    public IEnumerable<Command> Masters(Work kind) => Events.Select(e=>e.Input).Where(c=>c.Action==kind)
        .GroupBy(c=>c.Number).Select(g=>g.Last());
}
public interface IBooks
{
    Task<Entry> Append(Guid company,int revision,Command change);
    Task Rebuild(Guid company);
    Task<string[]> Diagnose(Guid company);
    Task<Books> Book(Guid company, int revision=0, Command? change=null);
}
