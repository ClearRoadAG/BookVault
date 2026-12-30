using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookVault.Infrastructure;

[DbContext(typeof(VaultContext)), Migration(Id)]
internal sealed class ImportMigration : Migration
{
    public const string Id = "20261230000500_Historical";
    protected override void Down(MigrationBuilder migration) => throw new NotSupportedException();
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        INSERT INTO Grants SELECT Company,Id,'imports.manage' FROM Roles
            WHERE Builtin=1 AND Name='Company Administrator';
        CREATE TABLE Profiles(Company TEXT REFERENCES Companies(Id), Name TEXT, Mapping TEXT NOT NULL,
            PRIMARY KEY(Company,Name)) STRICT;
        CREATE TABLE Imports(Company TEXT REFERENCES Companies(Id), Session TEXT, Actor TEXT NOT NULL REFERENCES Users(Id),
            Hash TEXT NOT NULL, Format TEXT NOT NULL, Mapping TEXT NOT NULL, Receipt TEXT NOT NULL,
            PRIMARY KEY(Company,Session)) STRICT;
        CREATE TABLE Historical(Company TEXT, Session TEXT NOT NULL, Position INTEGER NOT NULL,
            IdentityKey TEXT, Signature TEXT NOT NULL, Payload TEXT NOT NULL,
            PRIMARY KEY(Company,IdentityKey), FOREIGN KEY(Company,Session) REFERENCES Imports(Company,Session)) STRICT;
        CREATE INDEX HistoricalSession ON Historical(Company,Session,Position);
        CREATE INDEX HistoricalMatch ON Historical(Company,Signature);
        """);
}
