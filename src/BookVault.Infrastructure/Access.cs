using BookVault.Application;

namespace BookVault.Infrastructure;

internal sealed partial class LocalDatabase
{
    private bool Owner(Query q, Guid user) => q.One("SELECT 1 FROM Setup WHERE Owner=$0", user) != null;
    private const string Active = """
        FROM Members m JOIN Companies c ON c.Id=m.Company
        JOIN Roles r ON r.Company=m.Company AND r.Id=m.Role
        JOIN Grants g ON g.Company=m.Company AND g.Role=m.Role
        WHERE m.User=$0 AND m.Enabled=1 AND r.Enabled=1 AND c.Profile_Active=1
        AND (m.Expires IS NULL OR m.Expires>$1)
        """;
    private Choice[] Choices(Query q, Guid user) => q.Read("SELECT c.Id,c.Profile_Name " + Active +
        " AND g.Permission='company.view' ORDER BY c.Profile_Name,c.Id", r => new Choice(r.GetGuid(0), r.GetString(1)), user, Now);
    private string[] Rights(Query q, Ticket t) => q.Read("SELECT g.Permission " + Active +
        " AND m.Company=$2", r => r.GetString(0), t.User, Now, t.Company);
    private Ticket Guard(Query q, Guid company, params string[] permissions)
    {
        var t = Require(q);
        if (company == Guid.Empty || company != t.Company) throw Denied();
        var rights = Rights(q, t);
        if (!rights.Contains("company.view") || !permissions.All(rights.Contains)) throw Denied();
        return t;
    }
    public Task<bool> Allowed(Guid company, string permission) => Atomic(q =>
    {
        try { Guard(q, company, permission); return Permissions.All.Contains(permission); }
        catch (InvalidOperationException) { return false; }
    });
    public Task Switch(Guid company) => Atomic(q =>
    {
        var t = Require(q);
        if (!Choices(q, t.User).Any(x => x.Id == company)) throw Denied();
        ticket = t with { Company = company, Used = Now };
        Audit(q, "switch", t.User, company);
        return true;
    });
    private void Seed(Query q, Guid company, Guid user)
    {
        void Add(string name, IEnumerable<string> permissions, bool admin = false)
        {
            var id = Guid.NewGuid();
            q.Write("INSERT INTO Roles VALUES($0,$1,$2,1,1)", company, id, name);
            foreach (var p in permissions) q.Write("INSERT INTO Grants VALUES($0,$1,$2)", company, id, p);
            if (admin)
            {
                q.Write("INSERT INTO Members VALUES($0,$1,$2,1,$3,$3,NULL,$1)", company, user, id, Now);
                Audit(q, "member.created", user, company, id);
                Audit(q, "role.assigned", user, company, id);
            }
        }
        Add("Company Administrator", Permissions.All, true);
        var view = Permissions.All.Where(p => p.EndsWith(".view", StringComparison.Ordinal) && p != "users.view" && p != "roles.view");
        Add("Accountant", view.Concat(["transactions.create", "transactions.edit", "transactions.delete"]));
        Add("Standard User", view.Except(["reports.view"]).Append("transactions.create"));
        Add("Read-only User", view);
    }
    public Task<Member[]> Members(Guid company, string search = "") => Atomic(q =>
    {
        Guard(q, company, "users.view");
        return q.Read("""
            SELECT u.Id,Login,Display,Email,u.Enabled,m.Role,m.Enabled,Expires,u.Created,u.Modified,LastLogin,Changed
            FROM Members m JOIN Users u ON u.Id=m.User WHERE m.Company=$0 ORDER BY Login
            """, r => new Member(r.GetGuid(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3),
             r.GetBoolean(4), r.GetGuid(5), r.GetBoolean(6), r.IsDBNull(7) ? null : r.GetInt64(7),
             r.GetInt64(8), r.GetInt64(9), r.IsDBNull(10) ? null : r.GetInt64(10), r.GetInt64(11)), company)
            .Where(m => m.Login.Contains(Normalize(search)) || m.Display.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
    });
    public Task<Role[]> Roles(Guid company) => Atomic(q =>
    {
        Guard(q, company, "roles.view");
        return q.Read("""
            SELECT r.Id,r.Name,r.Enabled,r.Builtin,g.Permission FROM Roles r JOIN Grants g
            ON g.Company=r.Company AND g.Role=r.Id WHERE r.Company=$0 ORDER BY r.Name,g.Permission
            """, r => new { Id = r.GetGuid(0), Name = r.GetString(1), Active = r.GetBoolean(2), Builtin = r.GetBoolean(3), P = r.GetString(4) }, company)
            .GroupBy(x => new { x.Id, x.Name, x.Active, x.Builtin })
            .Select(g => new Role(g.Key.Id, g.Key.Name, g.Key.Active, g.Key.Builtin, g.Select(x => x.P).ToArray())).ToArray();
    });
    private Ticket Admin(Query q, Guid company)
    {
        var t = Guard(q, company, "users.manage", "roles.manage");
        if (q.One("SELECT 1 FROM Members m JOIN Roles r ON r.Company=m.Company AND r.Id=m.Role WHERE m.User=$0 AND m.Company=$1 AND r.Builtin=1 AND r.Name='Company Administrator'", t.User, company) == null)
            throw Denied();
        return t;
    }
    public Task SaveRole(Guid company, Guid? id, string name, bool active, string[] permissions) => Atomic(q =>
    {
        Admin(q, company);
        ValidateName(name);
        var grants = permissions.Distinct().ToArray();
        if (!grants.Contains("company.view") || grants.Except(Permissions.All).Any() ||
            grants.Any(x => x is "users.manage" or "roles.manage"))
            throw new ArgumentException("Include company.view. Identity management is reserved for Company Administrator.");
        if (id == null)
        {
            id = Guid.NewGuid();
            q.Write("INSERT INTO Roles VALUES($0,$1,$2,$3,0)", company, id, name, active);
        }
        else
        {
            if (q.One("SELECT 1 FROM Roles WHERE Company=$0 AND Id=$1 AND Builtin=0", company, id) == null) throw Denied();
            q.Write("UPDATE Roles SET Name=$2,Enabled=$3 WHERE Company=$0 AND Id=$1", company, id, name, active);
            q.Write("DELETE FROM Grants WHERE Company=$0 AND Role=$1", company, id);
        }
        foreach (var p in grants) q.Write("INSERT INTO Grants VALUES($0,$1,$2)", company, id, p);
        Audit(q, "permissions.modified", null, company, id);
        return true;
    });
    private void SetMember(Query q, Guid company, Ticket actor, Guid user, Guid role, bool enabled, long? expires)
    {
        if (!enabled)
        {
            role = q.Read("SELECT Role FROM Members WHERE Company=$0 AND User=$1", r => r.GetGuid(0), company, user).SingleOrDefault();
            if (role == Guid.Empty) throw Denied();
        }
        if (user == actor.User || Owner(q, user) || enabled &&
            q.One("SELECT 1 FROM Roles WHERE Company=$0 AND Id=$1 AND Enabled=1", company, role) == null) throw Denied();
        bool exists = q.One("SELECT 1 FROM Members WHERE Company=$0 AND User=$1", company, user) != null;
        q.Write("""
            INSERT INTO Members VALUES($0,$1,$2,$3,$4,$4,$5,$6)
            ON CONFLICT(Company,User) DO UPDATE SET Role=$2,Enabled=$3,Modified=$4,Expires=$5,Editor=$6
            """, company, user, role, enabled, Now, expires, actor.User);
        Audit(q, !enabled ? "member.removed" : exists ? "member.updated" : "member.created", user, company, role);
        Audit(q, "role.assigned", user, company, role);
    }
    public Task Assign(Guid company, string login, Guid role, bool enabled, long? expires = null) => Atomic(q =>
    {
        var actor = Admin(q, company);
        var user = q.Read("SELECT Id FROM Users WHERE Login=$0", r => r.GetGuid(0), Normalize(login)).SingleOrDefault();
        if (user == Guid.Empty) throw new ArgumentException("Check the existing username.");
        SetMember(q, company, actor, user, role, enabled, expires);
        return true;
    });
    private Ticket Global(Query q, Guid company, Guid? target = null)
    {
        var t = Admin(q, company);
        if (!Owner(q, t.User) || target == t.User || target != null &&
            q.One("SELECT 1 FROM Members WHERE Company=$0 AND User=$1", company, target) == null) throw Denied();
        return t;
    }
    public Task Create(Guid company, string login, string display, string? email, string password, Guid role) => Atomic(q =>
    {
        var actor = Global(q, company);
        SetMember(q, company, actor, Insert(q, login, display, email, password, company), role, true, null);
        return true;
    });
    public Task Edit(Guid company, Guid user, string display, string? email, bool enabled) => Atomic(q =>
    {
        Global(q, company, user);
        ValidateName(display);
        q.Write("UPDATE Users SET Display=$0,Email=$1,Enabled=$2,Modified=$3,Stamp=$4 WHERE Id=$5",
            display, email, enabled, Now, Guid.NewGuid(), user);
        Audit(q, enabled ? "account.updated.enabled" : "account.disabled", user, company);
        return true;
    });
    public Task Reset(Guid company, Guid user, string password) => Atomic(q =>
    {
        Global(q, company, user);
        Replace(q, user, password, "password.reset", company);
        return true;
    });
}
