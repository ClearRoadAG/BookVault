namespace BookVault.Application;

public enum Work { Account, Customer, Vendor, Tax, Invoice, Bill, Approve, Post, Payment, Credit, Reverse, Opening, Journal, Close }
public record Item(string Description, string Account, decimal Quantity, decimal Price, decimal Discount=0, string Taxes="", bool Inclusive=false);
public record Command(Work Action, string Number, DateOnly Date, string Name="", string Class="", string Subtype="",
    string Parent="", bool Inactive=false, string Contacts="", string Billing="", string ShippingOrPayment="",
    string Registration="", int Terms=0, decimal Limit=0, string Party="", DateOnly Due=default,
    string Reference="", string Account="", string Offset="", decimal Amount=0, Item[]? Lines=null);
public record Leg(string Account, decimal Signed, string Detail);
public record Charge(int Line,string Code,string Class,decimal Percent,decimal Value);
public record Entry(Command Input, Guid Actor, long At, Leg[] Legs, Charge[] Taxes, decimal Total,
    string Party, string Document, decimal DueChange, Command? PartySnapshot);
public record Books(string Currency, Entry[] Events)
{
    public int Revision => Events.Length;
    public IEnumerable<Command> Masters(Work kind) => Events.Select(e=>e.Input).Where(c=>c.Action==kind)
        .GroupBy(c=>c.Number).Select(g=>g.Last());
}
public interface IBooks
{
    Task<Books> Book(Guid company, int revision=0, Command? change=null);
}
