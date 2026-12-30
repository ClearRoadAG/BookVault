# SQLite schema at 79c4a17

|Relation|Key and purpose|Rules|
|---|---|---|
|Installation|Id fixed at 1, random 16-byte hex IdentityKey|CreatedUtc, Product fixed to BookVault. Only system row seeded.|
|__EFMigrationsHistory|MigrationId|EF ProductVersion and ordered version history are authoritative. EF also manages its migration lock.|
|Companies|Id GUID as TEXT|Created, Modified in UTC, Version positive INTEGER. Owned Profile columns share the row.|
|Limits|CompanyId + Id, with globally unique Id|Currency, Precision, Units. Optional company policy thresholds, never seeded. No posting logic.|

Companies and Limits are STRICT tables. Profile_Name must contain text. Profile_LegalName is optional. Profile_Country uses two uppercase letters and Profile_Currency three. Profile_Precision is 0–8. Profile_TimeZone is checked against the host time zone database. Profile_FiscalMonth and Profile_FiscalDay must form a valid recurring start in a non-leap year. Profile_Active is 0 or 1. SQL bounds the month and day separately. Application validation enforces the pair.

The unique company tuple (Id, Profile_Currency, Profile_Precision) supports the composite limit foreign key. FixedOwner blocks moving a limit. The first key column supports company-local lookups. No credentials, users, journals, balances or installation-wide preference overrides exist. Add system preferences only for a defined installation policy.
