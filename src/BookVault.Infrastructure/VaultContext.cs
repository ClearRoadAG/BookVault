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


internal static class Ownership
{
    // Keep the binding even after deletion. REPLACE can implicitly delete without firing delete triggers.
    internal const string Rules = """
        CREATE TABLE LimitOwners(Id TEXT COLLATE NOCASE PRIMARY KEY, CompanyId TEXT NOT NULL) STRICT, WITHOUT ROWID;
        INSERT INTO LimitOwners SELECT Id,CompanyId FROM Limits;
        CREATE TRIGGER RememberOwner BEFORE INSERT ON LimitOwners
          WHEN EXISTS(SELECT 1 FROM LimitOwners WHERE Id=NEW.Id)
          BEGIN SELECT RAISE(ABORT,'Owner already registered'); END;
        CREATE TRIGGER KeepOwner BEFORE DELETE ON LimitOwners
          BEGIN SELECT RAISE(ABORT,'Permanent binding'); END;
        CREATE TRIGGER FreezeOwner BEFORE UPDATE ON LimitOwners
          BEGIN SELECT RAISE(ABORT,'Permanent binding'); END;
        CREATE TRIGGER BindLimit BEFORE INSERT ON Limits BEGIN
          SELECT RAISE(ABORT,'Invalid owner') WHERE
            EXISTS(SELECT 1 FROM LimitOwners WHERE Id=NEW.Id AND CompanyId<>NEW.CompanyId)
            OR NOT EXISTS(SELECT 1 FROM Companies WHERE Id=NEW.CompanyId
              AND Profile_Currency=NEW.Currency AND Profile_Precision=NEW.Precision);
        END;
        CREATE TRIGGER RecordOwner AFTER INSERT ON Limits
          WHEN NOT EXISTS(SELECT 1 FROM LimitOwners WHERE Id=NEW.Id)
          BEGIN INSERT INTO LimitOwners VALUES(NEW.Id,NEW.CompanyId); END;
        CREATE TRIGGER LimitIdentity BEFORE UPDATE ON Limits
          WHEN NEW.Id<>OLD.Id OR NEW.CompanyId<>OLD.CompanyId
            OR NEW.Currency<>OLD.Currency OR NEW.Precision<>OLD.Precision
          BEGIN SELECT RAISE(ABORT,'Immutable limit identity'); END;
        CREATE TRIGGER CompanyIdentity BEFORE UPDATE ON Companies
          WHEN NEW.rowid<>OLD.rowid OR NEW.Id<>OLD.Id OR NEW.Profile_Currency<>OLD.Profile_Currency
            OR NEW.Profile_Precision<>OLD.Profile_Precision
          BEGIN SELECT RAISE(ABORT,'Immutable company identity'); END;
        CREATE TRIGGER ParentDelete BEFORE DELETE ON Companies
          WHEN EXISTS(SELECT 1 FROM Limits WHERE CompanyId=OLD.Id)
          BEGIN SELECT RAISE(ABORT,'Company in use'); END;
        CREATE TRIGGER ParentInsert BEFORE INSERT ON Companies
          WHEN EXISTS(SELECT 1 FROM Companies WHERE Id=NEW.Id COLLATE NOCASE OR rowid=NEW.rowid)
          BEGIN SELECT RAISE(ABORT,'Duplicate company'); END;
        """;
}

[DbContext(typeof(VaultContext)), Migration(Id)]
internal sealed class Integrity : Migration
{
    public const string Id = "20261230000300_Integrity";
    protected override void Up(MigrationBuilder migration)
    {
        migration.Sql(Ownership.Rules);
        migration.Sql("""
            CREATE UNIQUE INDEX CompanyIdentifiers ON Companies(Id COLLATE NOCASE);
            CREATE INDEX LimitAmounts ON Limits(CompanyId,Units);
            CREATE TRIGGER CurrencyScale BEFORE INSERT ON Companies
              WHEN (NEW.Profile_Currency,NEW.Profile_Precision) NOT IN
                (('USD',2),('JPY',0),('KWD',3),('TST',8))
              BEGIN SELECT RAISE(ABORT,'Unsupported currency scale'); END;
            """);
    }
    protected override void Down(MigrationBuilder migration) => throw new NotSupportedException();
}
