# Recovery procedure

An import uses the M3 gate, file lease and SQLite transaction. A receipt precedes a savepoint. Rows are inserted individually in one transaction. A recoverable cancellation or write failure rolls the savepoint back and records Cancelled or Rolled back with zero writes if the transaction is usable. Other exceptions abort the outer transaction. Rejected previews and a process loss before commit need not leave receipts.

After interruption reopen BookVault and inspect the selected company's history. If committed, review the saved checks and do not import again. Otherwise preview the original copy and compare its hash and mappings. The retry starts at row one. SQLite recovery discards uncommitted work. There is no partial resume or automatic removal of committed data.

Before migration the existing coordinator verifies an online snapshot and metadata. For disaster recovery the authorized installation owner must verify the chosen backup and pin its hash. Restore stages upgrades, checks ownership, snapshots the current database, invalidates sessions and checks the reopened fingerprint. Full restore affects other companies and later activity. Require an explicit operational recovery decision. No live restore was performed.
