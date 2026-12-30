using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookVault.Infrastructure;

[DbContext(typeof(VaultContext)), Migration(Id)]
internal sealed class ReferenceMigration : Migration
{
    public const string Id = "20261230000600_Reference";
    protected override void Down(MigrationBuilder migration) => throw new NotSupportedException();
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        CREATE TABLE ReferenceEvents(
            Company TEXT REFERENCES Companies(Id), Run TEXT, Revision INTEGER CHECK(Revision>0),
            Actor TEXT NOT NULL REFERENCES Users(Id), At INTEGER NOT NULL,
            Payload TEXT NOT NULL CHECK(json_valid(Payload)),
            PRIMARY KEY(Company,Run,Revision)) STRICT;
        CREATE TRIGGER ReferenceNoEdit BEFORE UPDATE ON ReferenceEvents
            BEGIN SELECT RAISE(ABORT,'Immutable reference history'); END;
        CREATE TRIGGER ReferenceNoDelete BEFORE DELETE ON ReferenceEvents
            BEGIN SELECT RAISE(ABORT,'Immutable reference history'); END;
        """);
}
