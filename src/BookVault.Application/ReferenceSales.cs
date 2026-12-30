namespace BookVault.Application;

public enum SalesStep { Read, Open, Draft, Issue, Receive, Match, Reverse, Close }
public sealed record SalesRequest(SalesStep Step, string Reference = "", decimal Amount = 0, string Detail = "");
public sealed record SalesEntry(SalesRequest Request, Guid Actor, long At, string Debit, string Credit, decimal Value);
public sealed record SalesSnapshot(string Currency, string? Invoice, decimal Bank, decimal Receivable,
    decimal Revenue, decimal StatementDue, int Matches, decimal? Difference, string[] Exceptions, SalesEntry[] History)
{
    public int Revision => History.Length;
}
public interface IReferenceSales
{
    Task<SalesSnapshot> Sales(Guid company, string run, int revision, SalesRequest request);
}
