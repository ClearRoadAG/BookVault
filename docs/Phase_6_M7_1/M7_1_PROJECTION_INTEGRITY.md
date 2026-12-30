# Projection integrity
```text
Session + company + rights + expected head
                  ↓
       SQLite write transaction
       ├─ immutable Books revision and signed legs
       ├─ Totals per company and account
       └─ Projected revision
                  ↓ commit or rollback together
 Books → independent reconstruction → compare key sets, decimals and head
```
Books is authoritative. Draft invoice and bill legs are previews. M7.1 keeps the existing primary keys and immutable triggers. Closing entries, postings, reversals and historical charges stay in history. Incremental posting reads the affected totals under the write transaction. An out-of-date watermark causes replay. A current watermark alone does not prove totals.

Rebuild requires company.manage plus read rights. It deletes only the company's derived balances, streams ordered revision, action and raw JSON legs, checks continuity and per-entry balance, and writes exact invariant decimal totals and head. Failure rolls back. SQLite floating-point SUM is avoided. The independent full Books read and Diagnose use complete Entry data. Diagnose additionally checks control, party, allocation and report relationships.

ScaleBaseline compares restored Totals to a separate JsonDocument walk over every raw leg with GetDecimal, without the application parser or reports. The synthetic scale dataset has no draft legs. Expected A +100002 and B −100002 after Next. IntegratedBooks covers mixed drafts, posts, credits, settlement and reversals. BooksAccessAndRace competes across instances and eight same-head calls. ClearingAndRecovery corrupts totals and abandons a transaction. RecoveryBoundaries also tests a bad projection with a valid digest.

On drift suspend entry, preserve evidence, compare History and ledger, authorize rebuild on an isolated working copy, rerun Diagnose and create a new verified copy. Never update original events or edit backup metadata to force acceptance. Full diagnostic review remains necessary. Correctly balanced fraudulent entries and external file replacement are outside these checks.
