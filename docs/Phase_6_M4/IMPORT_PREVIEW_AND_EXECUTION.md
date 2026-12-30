# Operator workflow

1. Select the correct company and open Data Import. The existing dashboard stays unchanged.
2. Review earlier imports. Select a receipt to inspect its rows and controls. The company grant applies to all history, profiles and submissions.
3. Choose CSV, XLSX, IIF, QBO or OFX. Load or edit the mapping. For multiple sheets run preview, choose one and repeat.
4. Check filename, format, counts, warnings, source values, normalized fields, duplicates and totals. Scroll horizontally for long projections. A failed control blocks commitment even when individual rows look ready.
5. Resolve mapping errors and preview again. Acknowledge legitimate repetitions explicitly. Confirm historical import is the only financial history write action. Saving a profile only writes configuration for this importer.
6. Monitor percentage during insertion. Cancel requests cooperative rollback. Completion requires the committed session ID. Inspect the saved receipt and reconciliation. Reopen the workspace to refresh history after cancellation.

Previews live in memory. The service re-reads the file, recomputes SHA-256 and compares the entire staged projection. Profiles, actor, company, filename, format, hash, UTC timestamp, counts, validation summary and checks support traceability. No whole source attachment is stored. Original row fields can still contain sensitive data.
