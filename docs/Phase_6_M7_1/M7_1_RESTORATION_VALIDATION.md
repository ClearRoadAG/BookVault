# Restore safety and verification
```text
local standalone pair + independently confirmed SHA-256
  → pin original read-only → byte-copy to fresh staging → flush and hash
  → Inspect exact staged bytes → migrate staged legacy schema if needed
  → compare company IDs + replay projections
    ├─ existing path → inspect installation, company set and setup owner
    │                  → pre-restore snapshot → SQLite transactional backup
    └─ empty path → refuse orphan journals → SQLite temporary destination → rename
  → reopen → Inspect + owners + business fingerprint + projection comparison
  → ready → new login → Diagnose and compare cutoff
```
Only a standalone backup is byte-copied. The source remains pinned against writes during staging. Both the original and staged hashes must match the confirmed digest. VerifyAsync separately inspects the standalone copy, including projections for Scale. RestoreAsync performs its own checks even if VerifyAsync was skipped. The old path ran Inspect on the original, twice on an unchanged current stage, on current and again within its three-check snapshot, then on reopened. The new current-schema existing-path restore needs four full inspections including the safety copy, plus one if external Verify is used. Upgrades still inspect and compare business fingerprints. No authentication stamp changes touch the supplied backup.

Before destination writes, stamps change on staging and ready/ticket are cleared. [SQLite destination transactions](https://www.sqlite.org/c3ref/backup_finish.html) protect existing replacement. A failed post-install validation can occur after the write committed. Stop, preserve the installed store and sidecars, retain the original and BeforeRestore pair and investigate before retrying. There is no automatic reversal after commit. Keep sufficient space for staging, journals and recovery copies. Do not reuse an unreadable or unrelated destination.

## Fault evidence
* RecoveryBoundaries pins a two-event reader, commits the third event with a nonempty WAL, backs up and recovers the 3.57 debit on a fresh path. An altered projection blocks manual publication, verification and restoration even with a matching hash. The failed attempt leaves the copy hash unchanged. Orphan WAL and partial pairs fail closed.
* With BV_TEST_PYTHON enabled a disposable SQLite child copies one page per step, exits with code 72 after more than half during backup and replacement, and the live destination retains revision four and valid diagnosis. This exercises SQLite interruption independently of the .NET wrapper. ClearingAndRecovery separately kills an uncommitted writer at code 71.
* Migration, catalog drift including recomputed hashes, unrelated installation, truncation, login, repeated cycles and transaction rollback are covered by the [automated record](M7_1_AUTOMATED_TEST_RESULTS.md). Physical power loss, disk exhaustion, WPF process death during publication and a second computer remain unverified.
