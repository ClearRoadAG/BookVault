using BookVault.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookVault.Infrastructure;

internal sealed class CompanyRow
{
    public Guid Id { get; set; }
    public required CompanyProfile Profile { get; set; }
    public DateTime Created { get; set; }
    public DateTime Modified { get; set; }
    public long Version { get; set; }
    public Company Value() => new(Id, Profile, DateTime.SpecifyKind(Created, DateTimeKind.Utc),
        DateTime.SpecifyKind(Modified, DateTimeKind.Utc), Version);
}

internal sealed record LimitRow(Guid CompanyId, Guid Id, string Currency, int Precision, long Units);

internal sealed class VaultContext(DbContextOptions<VaultContext> options, Guid owner = default)
    : DbContext(options)
{
    private Guid Owner => owner;
    protected override void OnModelCreating(ModelBuilder model)
    {
        var company = model.Entity<CompanyRow>();
        company.ToTable("Companies");
        company.HasQueryFilter(c => c.Id == Owner);
        company.Property(c => c.Version).IsConcurrencyToken();
        company.OwnsOne(c => c.Profile);
        var limit = model.Entity<LimitRow>();
        limit.ToTable("Limits");
        limit.HasKey(l => new { l.CompanyId, l.Id });
        if (Database.IsSqlite()) limit.Property(l => l.Units).HasColumnType("INTEGER");
        limit.HasIndex(l => new { l.CompanyId, l.Units }).HasDatabaseName("LimitAmounts");
        limit.HasQueryFilter(l => l.CompanyId == Owner);
        limit.HasOne<CompanyRow>().WithMany().HasForeignKey(l => l.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}

[DbContext(typeof(VaultContext)), Migration(Id)]
internal sealed class Foundation : Migration
{
    public const string Id = "20261230000100_Foundation";
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        CREATE TABLE Installation (
          Id INTEGER PRIMARY KEY CHECK(Id=1), IdentityKey TEXT NOT NULL UNIQUE,
          CreatedUtc TEXT NOT NULL, Product TEXT NOT NULL CHECK(Product='BookVault'));
        INSERT INTO Installation VALUES(1,hex(randomblob(16)),datetime('now'),'BookVault');
        CREATE TABLE Companies (
          Id TEXT PRIMARY KEY NOT NULL, Created TEXT NOT NULL, Modified TEXT NOT NULL,
          Version INTEGER NOT NULL CHECK(Version>0),
          Profile_Name TEXT NOT NULL CHECK(length(trim(Profile_Name))>0), Profile_LegalName TEXT,
          Profile_Country TEXT NOT NULL CHECK(Profile_Country GLOB '[A-Z][A-Z]'),
          Profile_Currency TEXT NOT NULL CHECK(Profile_Currency GLOB '[A-Z][A-Z][A-Z]'),
          Profile_Precision INTEGER NOT NULL CHECK(Profile_Precision BETWEEN 0 AND 8),
          Profile_TimeZone TEXT NOT NULL, Profile_FiscalMonth INTEGER NOT NULL CHECK(Profile_FiscalMonth BETWEEN 1 AND 12),
          Profile_FiscalDay INTEGER NOT NULL CHECK(Profile_FiscalDay BETWEEN 1 AND 31),
          Profile_Active INTEGER NOT NULL CHECK(Profile_Active IN (0,1)),
          UNIQUE(Id,Profile_Currency,Profile_Precision)) STRICT;
        """);
    protected override void Down(MigrationBuilder migration) => throw new NotSupportedException();
}

[DbContext(typeof(VaultContext)), Migration(Id)]
internal sealed class Policies : Migration
{
    public const string Id = "20261230000200_Policies";
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        CREATE TABLE Limits (
          CompanyId TEXT NOT NULL, Id TEXT NOT NULL UNIQUE, Currency TEXT NOT NULL,
          Precision INTEGER NOT NULL, Units INTEGER NOT NULL,
          PRIMARY KEY(CompanyId,Id),
          FOREIGN KEY(CompanyId,Currency,Precision) REFERENCES Companies(Id,Profile_Currency,Profile_Precision)
          ON DELETE RESTRICT) STRICT;
        CREATE TRIGGER FixedOwner BEFORE UPDATE OF CompanyId ON Limits
          WHEN NEW.CompanyId<>OLD.CompanyId BEGIN SELECT RAISE(ABORT,'Immutable owner'); END;
        """);
    protected override void Down(MigrationBuilder migration) => migration.Sql("DROP TABLE Limits");
}

