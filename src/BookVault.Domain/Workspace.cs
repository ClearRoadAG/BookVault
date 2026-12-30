namespace BookVault.Domain;

public sealed record Workspace
{
    public string? CompanyName { get; }
    public bool HasCompany => CompanyName is not null;

    public Workspace(string? companyName = null)
    {
        if (companyName is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(companyName);
        CompanyName = companyName?.Trim();
    }
}
