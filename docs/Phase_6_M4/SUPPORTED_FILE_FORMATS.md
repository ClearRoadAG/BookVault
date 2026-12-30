# Tested interchange subset

| Input | Reader and test | Limit |
|---|---|---|
| CSV | Tables, HistoricalRoundTrip, ReviewControls, RejectUnsafeAndChangedInputs | One table per file |
| XLSX | Tables, Workbook | One selected sheet per commit |
| IIF | Iif, IifGroups | Named lists and balanced signed groups |
| QBO | BankFeed, Statements | Bank statement subset only |
| OFX | BankFeed, Statements | Header 100/version 102 fixture and XML body fixture |
| QBW, QBB, QBM | No reader | Authorized Desktop conversion only |

Extension selects a candidate. ZIP signature and parser structure must agree. XML fixtures test the common element structure without certifying an entire OFX release. No XLS, encrypted workbooks, transaction corrections, payroll calculations, inventory costing or investment migration. Source-specific country, product and bank variants remain unvalidated.
