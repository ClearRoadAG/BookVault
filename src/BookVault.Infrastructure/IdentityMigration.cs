using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookVault.Infrastructure;

[DbContext(typeof(VaultContext)), Migration(Id)]
internal sealed class IdentityMigration : Migration
{
    public const string Id = "20261230000400_Identity";
    protected override void Down(MigrationBuilder migration) => throw new NotSupportedException();
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        CREATE TABLE Users(
          Id TEXT PRIMARY KEY, Login TEXT NOT NULL UNIQUE, Display TEXT NOT NULL, Email TEXT,
          Digest TEXT NOT NULL, Enabled INTEGER NOT NULL DEFAULT 1 CHECK(Enabled IN (0,1)),
          Created INTEGER NOT NULL, Modified INTEGER NOT NULL, Changed INTEGER NOT NULL,
          LastLogin INTEGER, Stamp TEXT NOT NULL, Failures INTEGER NOT NULL DEFAULT 0,
          Retry INTEGER NOT NULL DEFAULT 0) STRICT;
        CREATE TABLE Setup(Id INTEGER PRIMARY KEY CHECK(Id=1), Owner TEXT NOT NULL REFERENCES Users(Id)) STRICT;
        CREATE TABLE Roles(
          Company TEXT NOT NULL REFERENCES Companies(Id), Id TEXT NOT NULL, Name TEXT NOT NULL COLLATE NOCASE,
          Enabled INTEGER NOT NULL CHECK(Enabled IN (0,1)), Builtin INTEGER NOT NULL,
          PRIMARY KEY(Company,Id), UNIQUE(Company,Name)) STRICT;
        CREATE TABLE Grants(Company TEXT NOT NULL, Role TEXT NOT NULL, Permission TEXT NOT NULL,
          PRIMARY KEY(Company,Role,Permission), FOREIGN KEY(Company,Role) REFERENCES Roles(Company,Id)) STRICT;
        CREATE TABLE Members(
          Company TEXT NOT NULL, User TEXT NOT NULL REFERENCES Users(Id), Role TEXT NOT NULL,
          Enabled INTEGER NOT NULL CHECK(Enabled IN (0,1)), Created INTEGER NOT NULL, Modified INTEGER NOT NULL,
          Expires INTEGER, Editor TEXT NOT NULL REFERENCES Users(Id),
          PRIMARY KEY(Company,User), FOREIGN KEY(Company,Role) REFERENCES Roles(Company,Id)) STRICT;
        CREATE INDEX ByUser ON Members(User,Company);
        CREATE TABLE SecurityEvents(Id INTEGER PRIMARY KEY, At INTEGER NOT NULL, Event TEXT NOT NULL,
          Actor TEXT REFERENCES Users(Id), Company TEXT REFERENCES Companies(Id), Subject TEXT REFERENCES Users(Id), Role TEXT) STRICT;
        CREATE INDEX ByCompany ON SecurityEvents(Company,At);
        """);
}
