# Database changes

EF Core migration 20261230000600_Reference appends a STRICT ReferenceEvents table keyed by Company, Run and Revision. Company and Actor reference Companies and Users. At uses UTC Unix seconds. Payload records the request, actor, time and paired posting as JSON. Decimal values round-trip via System.Text.Json and C# decimal. Money.Encode verifies the existing currency scale and signed 64-bit minor-unit range. No SQLite REAL arithmetic is used.

Update and delete triggers protect event history. The ordered key supports scoped replay. Existing migrations and business tables are unchanged. The schema catalog accepts known earlier versions for upgrade. Initialization snapshots old stores first. Fingerprinting includes M4 archive data and now all reference events. Restore checks the staged and reopened copies and requires fresh login.

Use the existing verified recovery process with a compatible binary and protected backup. Down migration is unsupported. Never open the upgraded store with M4. The M4 upgrade fixture preserves a mapping and verifies the pre-upgrade backup schema. Separate integration coverage exercises historical import and restore.
