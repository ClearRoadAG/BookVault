using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace BookVault.Infrastructure;

[DbContext(typeof(VaultContext)), Migration(Id)]
internal sealed class BooksMigration : Migration
{
    public const string Id = "20261230000700_Books";
    protected override void Down(MigrationBuilder migration) => throw new NotSupportedException();
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        DROP TRIGGER CurrencyScale;
        CREATE TRIGGER CurrencyScale BEFORE INSERT ON Companies
          WHEN (NEW.Profile_Currency,NEW.Profile_Precision) NOT IN
            (('CAD',2),('USD',2),('JPY',0),('KWD',3),('TST',8))
          BEGIN SELECT RAISE(ABORT,'Unsupported currency scale'); END;
        CREATE TABLE Books(
            Company TEXT NOT NULL REFERENCES Companies(Id), Revision INTEGER CHECK(Revision>0),
            Actor TEXT NOT NULL REFERENCES Users(Id), At INTEGER NOT NULL,
            Payload TEXT NOT NULL CHECK(json_valid(Payload)),
            PRIMARY KEY(Company,Revision)) STRICT;
        CREATE TRIGGER BooksUnique BEFORE INSERT ON Books
          WHEN EXISTS(SELECT 1 FROM Books WHERE (Company=NEW.Company AND Revision=NEW.Revision) OR rowid=NEW.rowid)
          BEGIN SELECT RAISE(ABORT,'Duplicate event'); END;
        CREATE TRIGGER BooksNoEdit BEFORE UPDATE ON Books
            BEGIN SELECT RAISE(ABORT,'Immutable books'); END;
        CREATE TRIGGER BooksNoDelete BEFORE DELETE ON Books
            BEGIN SELECT RAISE(ABORT,'Immutable books'); END;
        """);
}

