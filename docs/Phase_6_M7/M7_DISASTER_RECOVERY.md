# Disposable-store recovery

## Procedure
1. Stop other writers. Authenticate as the setup owner. Create a local backup and retain the database and matching JSON verification metadata together. Record the independently trusted checksum. Keep separately protected offline copies.
2. Verify before use. The existing verifier rejects sidecar journals, checksum mismatch and schema or metadata drift. Inspect runs SQLite integrity_check, foreign_key_check, trusted migration catalog checks and company validations. Verification alone does not establish accounting accuracy.
3. If damage is suspected, preserve the complete affected store including journal files. Do not restore over an unreadable live file. Use a separate clean location. Select a previously verified standalone copy and confirm the checksum. Recovery stages and upgrades a copy, verifies company ownership and installation compatibility for existing destinations, takes a pre-restore snapshot where applicable, rotates user stamps and reopens for verification.
4. Log in again, inspect latest History, run Check integrity, reconcile trial balance and outstanding bank items to the recorded cutoff and compare company IDs. Explicitly authorize any re-entry after that cutoff. Restore loses later changes. Never treat a checksum stored beside the file as independent proof of origin.

## Executed scenarios
ClearingAndRecovery uses a fresh test root. Two backup, verify, interrupt, restore and login cycles check the ledger and totals. A transaction adding Books rows and changing Totals is abandoned. With BV_TEST_PYTHON set, an isolated local Python sqlite3 child also exits via os._exit(71) after both writes without commit, close or disposal. Reopening retains the original revision and the diagnostic passes. This tests sudden writer death, not power loss or forced termination of the desktop.

Truncating a disposable backup to 100 bytes causes verification failure. Truncating the test primary to 100 bytes prevents startup. After preserving that file under a quarantine name the test restores an intact copy into the empty path and checks login and accounting integrity. Prior suites cover replacement, drift, failed migrations, stale credentials, unrelated installations and pre-migration copies.

No clean second machine was available. A separately approved clean Windows VM or isolated physical host is required for independent installation, account, permissions, dependency, upgrade and restore qualification. No virtualization software was installed. No recovery time or data loss service level is established.
