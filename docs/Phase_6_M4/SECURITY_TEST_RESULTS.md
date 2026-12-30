# Security and reliability evidence

The Release run at 2a8f628 passed the following executable cases.

| Cases | Boundary exercised |
|---|---|
| ImportGuards | Active company, user, role, logout and invalid contexts |
| HistoricalRoundTrip | Untrusted Role column, member counts, cancellation, replay and restored exact values |
| RejectUnsafeAndChangedInputs | High-ratio ZIP, invalid UTF-8, explicit legacy decoding, changed source |
| Statements | DTD rejection for each extension and syntax |
| InvoiceAndStatementControls | Size, relative path, unsupported extension, references and control differences |
| Workbook, ReviewControls, IifGroups | Invalid archive, broken quotation, malformed amounts, orphan splits and unsupported records |
| UpgradeM3AndRecoverInterruptedImport | Verified M3 upgrade backup, connection loss without commit, retry |

The local file cap is 8,000,000 bytes. Tables allow 128 columns, 8,192 characters per field and up to 50,000 data rows, subject to aggregate budgets. XLSX permits 256 entries, 24 MB declared total, 12 MB per entry and a 250x ratio plus 4 KiB allowance. XML has no resolver, prohibits DTDs and limits depth, nodes and character count. Parse in memory with no extracted filesystem paths. No imported content is executed. SQL values use parameters. Import code emits no financial diagnostic logs.

Residual risk includes filesystem races under a hostile Windows profile, parser adversarial workloads, stale cached formulas and the sensitivity of original fields and backups. No penetration testing, broad fuzz campaign, physical power interruption or production hardening certification is claimed.
