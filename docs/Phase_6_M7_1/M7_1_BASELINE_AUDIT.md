# Baseline before edits
Outer master unborn, untracked project tree. Independent Source phase-6-m6 clean at 4cf1271 evidence, 7b99731 implementation, 2641764 M6 evidence after 59de04b. Lab SDK 10.0.405. M7 records 67/67 in both configurations. scale.log confirms historical M6 100k timing. Architecture, design and Validation retain offline modular WPF and conditional evaluation only.
Scale 20261230000800 adds five JSON indexes, Totals and Projected. Append selects context, Book reads history. Recovery repeats full Inspect including integrity_check three times per snapshot and twice on unchanged current-schema staging. Matches reported features and plausible regression. Migration state assessed from source and disposable fixtures only.

## Audit addendum after baseline capture
Reviewed the target architecture, design database boundaries, Validation/FINAL_ARCHITECTURE_APPROVAL, M6 performance, M7 acceptance, performance, limitations, accounting integrity, recovery, security, Canadian tax and automation evidence against the implementation. Lab SDK outside PATH used explicitly. No disposable second Windows environment identified. No real database opened. Historical M7 67/67 is evidence from M7, not a new baseline full-suite run.

The pre-edit Release ScaleBaseline executable from 4cf1271 passed with 110,002 events before Next, 1,904.98 ms replay, 445.82 ms reports, 1,475.60 ms rebuild, 14.89 ms incremental append, 10,858.50 ms backup, 31,869.89 ms verify plus restore and 1,742.73 ms later snapshot append. Its run overlapped a separate M6 fixture. See M7_1_PERFORMANCE_COMPARISON.md for sequential results.

## Migration audit
Validation.cs constructs its trusted catalogs from the shipped migrations in order. Foundation → Policies → Integrity → Identity → Import → Reference → Books (20261230000700_Books) → Scale (20261230000800_Scale). Verify both sqlite_schema and __EFMigrationsHistory on disposable stores. M7.1 leaves all eight unchanged. No DDL or destructive conversion required. The new event is appended at the end of Work, preserving the numeric values of existing JSON. Only use correction-aware binaries after introducing that event.

UpgradeFromBooks strips only the synthetic store's M7 additions and exercises M6-to-Scale backfill. UpgradeFromReference, earlier policy migration and rollback cases exercise older catalogs. This is evidence for test-created databases only. Previous commits and documentation preserved. The independent outer Git tree remains uninitialized for project history.
