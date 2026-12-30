# Integrity verification

Run Check integrity from the company workspace. The operation reads the guarded current company and produces issue categories with identifiers. No financial correction is applied. Full snapshot loads also independently compare the current projection watermark and account totals and display a warning on discrepancies.

| Check | Evidence or independent calculation |
|---|---|
| Journals | Sum signed legs per posted event. Reject imbalanced commits. Skip draft preview legs. |
| Projection | Accumulate a new account dictionary directly from signed legs. Compare both key sets and exact decimal values, plus revision count and head. |
| Statements | Compare trial rows to reconstructed amounts and the two balance sheet totals to one another. Compare P&L with the negative net of nominal accounts. |
| AR and AP | Recalculate outstanding amounts from drafts with live posts less unreversed credits and payments. Compare against document DueChange activity, party report and signed control account. |
| History | Check posting identities, close dates, repeated reversal references and opposite signed original legs and due change. SQL triggers retain posted history. |
| Fault injection | ClearingAndRecovery changes only disposable derived totals, detects the same difference on repeated reads, rebuilds, verifies zero differences and exercises recovery. |

Stop entry on unexplained differences. Preserve the database and verified copy. Compare GeneralLedger, PartyStatement and History. Rebuild totals is a separate company-management action that discards only the derived totals and recreates them under transaction. Recheck afterwards. If a discrepancy persists, quarantine and investigate. Never rewrite ledger events to force agreement.

The diagnostic shares the application's report renderer, with independent raw-leg and allocation calculations. It cannot detect a balanced but commercially wrong entry, prove that an authorized source document exists or certify an adversarially modified file. It does not replace external accounting review.
