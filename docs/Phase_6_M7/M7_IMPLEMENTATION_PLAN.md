# M7 implementation and acceptance plan
Preserve 2641764, offline identity, WPF services and immutable SQLite Books. M6 Release reproduction at 15,002 events measured 286.54 ms read and 288.61 ms snapshot write. Repeat with 100,000 journals plus 5,000 customers and 5,000 vendors, measuring seed separately from read, reports, commit and verified restore.

1. Add migration 008 with company indexes and rebuildable exact balances. Require migration fingerprint equality, zero diagnostic differences and faster warm journal commit than M6 snapshot write. Measure legacy snapshot separately. Reject stale revisions and number reuse.
2. Extend existing command and report model for typed directories, sequences, effective taxes and bank clearing. Require duplicate, over-allocation, closed date and repeated completion rejection with unchanged revision. Check inclusive component totals, reversals and independent control totals.
3. Run complete Release and Debug suites on disposable stores. Require zero failures, repeated verified restores, crash rollback, corruption rejection and recovery.
4. Gate release on four DPI levels, multi-display, input and assistive technology, both themes, print and PDF, sustained memory, clean machine recovery, tax and security review. Record unavailable trials as open. No M8.
