# Migration and recovery

20261230000400_Identity follows 20261230000300_Integrity. Seven new strict tables add identity without changing financial columns or M2 triggers. Schema validation reconstructs all four trusted catalogs from migrations and checks exact ordered history. Ownership validation covers both Integrity and Identity.

For existing data the M2 path inspects integrity, creates a SQLite snapshot, checks its metadata and SHA-256 manifest and reopens it before migration. A financial fingerprint compares ordered business fields, integer units and arbitrary precision totals before and after. Unknown schemas, outstanding migration locks and invalid scales stop initialization. New installations use a temporary file.

Recovery is forward-only. Preserve live files and sidecars, stop all hosts and retain the verified pre-upgrade pair. Verify independently against a trusted checksum. Restore to an isolated location first, validate installation, company IDs, balances and membership state. Use the matching older binary and pre-migration snapshot for a coordinated M2 rollback. Never drop identity tables from a live database. A populated M3 installation rejects in-place recovery from a different or missing setup owner.

M3 restore stages a validated copy, backs up an existing destination, rotates user stamps and verifies the installed result. Credentials, retry counters, permissions and audit history revert to backup time. Reconcile subsequent revocations and password changes before reopening. Protect backups like the live database. Checksums provide corruption detection only.

MeasurementsAndM2 migrates three synthetic Integrity databases with 9,007,199,254,740,993 units and verifies 90,071,992,547,409.93 USD. DatabaseTests also covers legacy policies, integer extremes, rollback, tampering, exact totals, raw ownership and restoration. InterruptedWriteAndReplacement defers FK checking inside its abandoned transaction so rollback remains exercised.
