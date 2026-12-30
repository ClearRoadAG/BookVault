using BookVault.Application;
using BookVault.Domain;

namespace BookVault.Infrastructure;

internal sealed class CompanyOperation(VaultContext db, CompanyRow row, Action<string> guard) : ICompanyOperation
{
    public bool Cancelled { get; private set; }
    public void Rollback() => Cancelled = true;
    public Company Current { get { guard("company.view"); return row.Value(); } }

    public void Update(CompanyProfile profile)
    {
        guard("company.manage");
        profile.Validate();
        if (profile.Currency != row.Profile.Currency || profile.Precision != row.Profile.Precision)
            throw new ArgumentException("Base currency and scale are fixed.");
        row.Profile = profile;
        row.Version = checked(row.Version + 1);
        row.Modified = DateTime.UtcNow;
        db.SaveChanges();
    }

    public void AddLimit(CompanyLimit limit)
    {
        guard("settings.manage");
        if (limit.CompanyId != row.Id || limit.Id == Guid.Empty || limit.Currency != row.Profile.Currency)
            throw new ArgumentException("Invalid company, identifier or currency.");
        int scale = row.Profile.Precision;
        db.Add(new LimitRow(row.Id, limit.Id, limit.Currency, scale, Money.Encode(limit.Amount, scale)));
        db.SaveChanges();
    }

    public CompanyLimit? FindLimit(Guid id)
    {
        guard("company.view");
        var item = db.Set<LimitRow>().SingleOrDefault(l => l.Id == id);
        return item == null ? null : new(item.CompanyId, id, item.Currency, Money.Decode(item.Units, item.Precision));
    }
}
