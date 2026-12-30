# Financial storage | F1

Checkpoint 9c53100 reproduced F1 using the unchanged isolated Program.cs. The Policies migration creates STRICT Limits with Units INTEGER. The fixture replaced just that declaration with REAL while retaining the migration IDs, keys, foreign key and FixedOwner. LocalDatabase.Inspect checked names and counts. OpenLive checked identity and the maximum version. Neither examined the declaration. Recovery.Snapshot, Verify and RestoreAsync trusted the same incomplete inspection.

CompanyOperation.AddLimit used Money.Encode and bound Int64 9007199254740993. REAL affinity stored binary64 9007199254740992 at this magnitude. FindLimit decoded the already rounded value. BackupDatabase faithfully copied it. See before.log for both .92 reads and isolated.log for .93 after correction.

## Contract

17ecc49 retains decimal at the API, checked signed Int64 in LimitRow and explicitly mapped SQLite INTEGER. There is no floating converter. Money.Encode rejects nonzero excess places before multiplication. Decode divides in decimal. Money.Round remains a separate opt-in ties-to-even operation. Signed zero has one stored value. For scale s the inclusive interval is −9223372036854775808 / 10^s through 9223372036854775807 / 10^s.

|Code|Scale|Smallest increment|Maximum|
|---|---:|---:|---:|
|JPY|0|1|9223372036854775807|
|USD|2|0.01|92233720368547758.07|
|KWD|3|0.001|9223372036854775.807|
|TST (synthetic only)|8|0.00000001|92233720368.54775807|

This limited catalogue follows audit fixtures. Other combinations require explicit approval and migration review. CompanyProfile.Validate and CurrencyScale enforce it. Scale is immutable. No foreign exchange is implied.

LimitAmounts indexes (CompanyId,Units). Use integer parameters and compare, order and sum within an owner. SUM raises on integer overflow. Migration verification uses BigInteger. Avoid TOTAL, AVG, overflowing SQL arithmetic and floating parameters. SQLite can losslessly coerce inputs into INTEGER and cannot recover precision lost by an external client before binding. Only checked application inputs are supported.

Decimal text would need a sortable canonical encoding and exact aggregation beyond SQLite numeric coercion. Integers preserve existing v2 rows and map to PostgreSQL bigint. PostgreSQL deployment and provider migrations remain untested.
