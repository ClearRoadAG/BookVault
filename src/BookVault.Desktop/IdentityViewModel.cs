using BookVault.Application;
using BookVault.Domain;

namespace BookVault.Desktop;

public sealed class IdentityViewModel(IAuthentication authentication, IAccess access, IAccounts accounts, ICompanies companies, IDatabase database)
{
    public IAuthentication Authentication => authentication;
    public IAccess Access => access;
    public IAccounts Accounts => accounts;
    public Session? Session { get; private set; }
    public Guid Company => Session?.Company ?? Guid.Empty;
    public bool Can(string permission) => Session?.Permissions.Contains(permission) == true;
    public bool Owner => Session?.Owner == true;
    public bool Setup { get; private set; }
    public async Task Refresh(bool activity = false)
    {
        Session = await authentication.Current(activity);
        Setup = Session == null && await authentication.NeedsSetup();
    }
    private static CompanyProfile Profile(string name) => new(name.Trim(), null, "US", "USD", 2, "UTC", 1, 1);
    public async Task Enter(string login, string display, string password, string company)
    {
        if (Setup)
        {
            if (string.IsNullOrWhiteSpace(company) && (await database.CheckAsync()).Companies == 0)
                throw new ArgumentException("Enter your first company name.");
            await authentication.Setup(login, display, password, string.IsNullOrWhiteSpace(company) ? null : Profile(company));
        }
        if (!await authentication.Login(login, password)) throw new ArgumentException("Sign-in failed. Check your details or try again later.");
    }
    public async Task AddCompany(string name)
    {
        var c = await companies.CreateAsync(Profile(name));
        await access.Switch(c.Id);
    }
}
