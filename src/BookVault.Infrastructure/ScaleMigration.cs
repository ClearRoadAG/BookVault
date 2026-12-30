using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace BookVault.Infrastructure;

[DbContext(typeof(VaultContext)), Migration(Id)]
internal sealed class ScaleMigration : Migration
{
    public const string Id = "20261230000800_Scale";
    protected override void Down(MigrationBuilder migration) => throw new NotSupportedException();
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        CREATE INDEX BookKind ON Books(Company,json_extract(Payload,'$.Input.Action'),Revision);
        CREATE INDEX BookControl ON Books(Company,json_extract(Payload,'$.Input.Account'),json_extract(Payload,'$.Input.Action'));
        CREATE INDEX BookNumber ON Books(Company,json_extract(Payload,'$.Input.Number'));
        CREATE INDEX BookDocument ON Books(Company,json_extract(Payload,'$.Document'));
        CREATE INDEX BookParty ON Books(Company,json_extract(Payload,'$.Party'));
        CREATE TABLE Totals(Company TEXT, Account TEXT, Amount TEXT NOT NULL,
            PRIMARY KEY(Company,Account)) STRICT;
        CREATE TABLE Projected(Company TEXT PRIMARY KEY, Revision INTEGER NOT NULL) STRICT;
        """);
}
