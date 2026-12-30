using BookVault.Domain;

namespace BookVault.Application;

public record Choice(Guid Id, string Name);
public record Session(Guid User, string Display, Guid Company, Choice[] Companies, string[] Permissions, bool Owner);
public record Member(Guid Id, string Login, string Display, string? Email, bool Enabled,
    Guid Role, bool Active, long? Expires, long Created, long Modified, long? LastLogin, long Changed);
public record Role(Guid Id, string Name, bool Active, bool Builtin, string[] Permissions);

public static class Permissions
{
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly<string>([
        "company.view","company.manage","users.view","users.manage","roles.view","roles.manage",
        "customers.view","vendors.view","transactions.view","transactions.create","transactions.edit",
        "transactions.delete","reports.view","settings.manage","imports.manage"]);
}

public interface IPasswords
{
    string Hash(string password);
    bool Verify(string password, string encoded, out bool upgrade);
}
public interface IAuthentication
{
    Task<bool> NeedsSetup();
    Task Setup(string login, string display, string password, CompanyProfile? initial);
    Task<bool> Login(string login, string password);
    Task Logout();
    Task<Session?> Current(bool activity = false);
    Task ChangePassword(string oldPassword, string password);
}
public interface IAccess
{
    Task Switch(Guid company);
    Task<bool> Allowed(Guid company, string permission);
    Task<Member[]> Members(Guid company, string search = "");
    Task<Role[]> Roles(Guid company);
    Task SaveRole(Guid company, Guid? id, string name, bool active, string[] permissions);
    Task Assign(Guid company, string login, Guid role, bool enabled, long? expires = null);
}
public interface IAccounts
{
    Task Create(Guid company, string login, string display, string? email, string password, Guid role);
    Task Edit(Guid company, Guid user, string display, string? email, bool enabled);
    Task Reset(Guid company, Guid user, string password);
}
