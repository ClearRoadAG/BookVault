# Reconciliation corrections
Use **UndoMatch** for a wrong allocation before completion. For an erroneous import, including a completed one, select **VoidStatement**, supply a unique event number, effective date, latest active statement number and printable reason. Confirm the action. All matches on that statement are released. Reimport under a new statement number and match again. A real fee or correction to accounting still requires an authorized balanced journal or reversal. Voiding makes no accounting entry.

```text
Bank → Import → partial or exact matches → Complete
         │                 │                 │
         └─────────────────┴─────────────────┘
                    VoidStatement
                          ↓
         Released ledger movements → new Import → match → Complete
```

* Authorization uses the current company, four read permissions, company.manage and expected revision under the same transaction. Every accepted correction appends actor, time, reference, reason and derived account. Books triggers protect existing rows. The Reconciliations report retains the original completion and correction. Audit by revision and actor in Books.
* Only the latest active statement per bank in an open period can be voided. Work backward through later statements if appropriate. Correction dates must cover previous bank activity. Repeated voids, matching a voided statement and undo against released matches fail. Corrected earlier cutoffs are deferred in as-of bank views until the void date. Same-day ordering is by revision.
* Stable row IDs are unique ignoring case across active imports for that bank. A void releases the IDs for reuse. Opening must carry forward from the last active completion. Automatic matches require an unambiguous date and exact balance. Explicit partial amounts must fit both signed residuals. Completion checks unresolved lines and cleared ledger. Changed external IDs can evade business duplicate detection.
* CorrectStatementWithoutRewritingHistory exercises completed and partial correction, prior-day report, reimport, duplicate IDs, later dependency and period closure. ClearingAndRecovery exercises CSV, signed limits, adjustments, undo and completion. No second approver or cross-currency conversion. Use only correction-aware builds after a void. Older builds do not understand this appended action.
