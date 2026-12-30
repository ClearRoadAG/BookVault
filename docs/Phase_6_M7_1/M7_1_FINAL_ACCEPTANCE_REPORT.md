# M7.1 acceptance decision
**B. Accepted with conditions for synthetic engineering only. Production use remains blocked.** Stop at M7.1 for owner review. No M8 activity.

## Measured outcomes
* [Build and case evidence](M7_1_AUTOMATED_TEST_RESULTS.md) records 69/69 passes each in Debug and Release, zero warnings or errors. All prior cases retained. The added shell field check passed separately in both.
* [Sequential Release comparison](M7_1_PERFORMANCE_COMPARISON.md) uses 100,000 journals plus 10,000 parties. Backup moved from 9312.07 to 8205.19 ms (11.9% reduction). Verify plus existing-store restore moved from 26345.94 to 21105.67 ms (19.9% reduction). M6 measured 6179.16 and 16072.77 ms. No guarantee of M6 parity or of a recovery time objective.
* Full read rose from 1501.87 to 1721.55 ms, incremental append from 13.81 to 22.94 ms and compatibility write from 1015.02 to 1442.76 ms. Treat these as open performance risks pending repeated trials. Three reports fell from 317.43 to 191.35 ms and rebuild from 1124.21 to 801.32 ms.
* [Index and copy analysis](M7_1_BACKUP_PERFORMANCE.md) supports retaining the posting indexes. [Restore evidence](M7_1_RESTORATION_VALIDATION.md) covers a pinned WAL reader, abrupt page-copy exits, bad projections, fresh-path recovery, rollback, owner checks and reauthentication.
* [Projection integrity](M7_1_PROJECTION_INTEGRITY.md) includes raw debit and credit reconstruction after recovery, exact opposite 100,002 balances, controlled repair, duplicate denial and contention. [Reports and Canadian assumptions](M7_1_ACCOUNTING_PERFORMANCE.md) separate tested arithmetic from professional review.
* [Correction workflow](M7_1_BANK_RECONCILIATION_CORRECTIONS.md) records void and reimport by authorized users. No original statement, completion or financial post is edited. Only use correction-aware builds thereafter.
* [Security regression](M7_1_SECURITY_REGRESSION.md) passed the covered role and cross-company tests. [File protection](M7_1_DATABASE_SECURITY.md) remains inadequate for production custody. No Windows settings changed.

## Conditions to lift before production
1. Qualify signed deployment and [independent Windows recovery](M7_1_CLEAN_MACHINE_RECOVERY.md), protected backup transport, separately recoverable keys, restrictive permissions and external audit retention.
2. Complete [desktop qualification](M7_1_WINDOWS_COMPATIBILITY.md), physical disruption tests and longer memory/load trials. Benchmark representative transaction mixes on target hardware.
3. Obtain professional confirmation of Canadian tax treatment, accounting policy and reconciliation authority. See [remaining limitations](M7_1_KNOWN_LIMITATIONS.md).

## Change control
[Baseline](M7_1_BASELINE_AUDIT.md) at 4cf1271 on Source branch phase-6-m6. 592786f contains the changes and core tests. 0c2d9c4 extends shell validation. The subsequent documentation commit mirrors this evidence folder in Source/docs/Phase_6_M7_1. The outer workspace remains a separate uncommitted repository. No original migration, reconstruction artifact, actual business store or previous evidence was changed. No additional software or vendor dependency introduced.
