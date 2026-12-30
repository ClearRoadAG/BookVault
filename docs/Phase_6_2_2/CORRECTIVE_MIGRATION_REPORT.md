# Corrective migration

20261230000300_Integrity follows Foundation and Policies. 3ce8602 added the version and e0de1a9 staged forward recovery. Supported v2 already stores exact integers. The migration adds bindings, guards and indexes without rewriting company or financial rows. Unsupported scales stop with a profile count. Divergent REAL files are rejected in full. All amounts there require reconciliation against an authoritative source. Individual lost cents cannot be inferred from binary64.

Initialization inspects the source, checks the EF lock, takes a BeforeMigration online backup and verifies the standalone file, SHA-256 sidecar and health. Restore uses a verified pinned input and migrates a staged copy. EF applies transactional DDL and records history. Upgrade compares ordered SHA-256 fingerprints covering every company column, every limit including owner and units, counts and per-owner BigInteger totals. It rechecks version, integrity, foreign keys and bindings before readiness. A post-commit verification failure leaves the coordinator unavailable and the verified original backup separate.

## Executed recovery checks

* Foundation table collision rejected before DDL. After removal of the synthetic collision, three initializations retained profile and version seven. Upgrade also restored the Foundation safety copy.
* MigratePoliciesAndRestoreExact seeded eight signed rows including both endpoints and 2^53 ± 1. Both the old safety copy and current snapshot restored eight exact values and retained update protection.
* RollbackMidMigrationOnAmbiguousKeys inserted v2 keys ABC and abc. New binding uniqueness failed with SQLite 19 inside migration. LimitOwners creation rolled back, Policies stayed current, 9007199254740994 units remained and the preflight backup verified. CheckAsync refused use.
* A populated migration lock failed safely. No abrupt migration kill was simulated.

On failure preserve the database, sidecars and backup pair. Keep writers closed. Verify the selected pre-migration pair and recover to a separate location using a compatible reviewed build. Compare identifiers, counts, owner totals and integrity before any switch. Ambiguous keys or values require explicit reconciliation. Never clear locks, edit history or downgrade automatically.
