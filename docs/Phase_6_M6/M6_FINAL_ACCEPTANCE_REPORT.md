# M6 technical acceptance
**B. Accepted with conditions for isolated synthetic evaluation only. Production approval withheld.**

M5 was a rehearsal scoped by company and run, without a general ledger. Its report was consistent with the source and fixtures. M6 retains that pathway and reuses its authentication, permission checks, company precision, transactional storage and recovery infrastructure. It gives ordinary accounting records a separate company event history. Existing historical archives and rehearsals do not enter current balances.

## Delivered
- [Account structure and openings](M6_CHART_OF_ACCOUNTS.md), [customers and vendors](M6_CUSTOMER_VENDOR_MODULES.md), [sales](M6_SALES_AND_RECEIVABLES.md) and [purchases](M6_PURCHASES_AND_PAYABLES.md).
- [Ledger](M6_GENERAL_LEDGER.md), [nine report views](M6_FINANCIAL_REPORTING.md), statements, tax details, source selection, CSV and PDF generation and invoice printing.
- [CAD and configurable component taxes](M6_CANADIAN_TAX_FOUNDATION.md), [authorization and migration controls](M6_SECURITY_AND_ACCOUNTING_INTEGRITY.md), integrated WPF pages and [test evidence](M6_AUTOMATED_TEST_RESULTS.md).
- [Measured load and recovery](M6_PERFORMANCE_RESULTS.md) and [open qualification conditions](M6_KNOWN_LIMITATIONS.md).

## Decision basis
The synthetic ledger balanced at 677.50 per side before settlement. Assets and liabilities plus equity each reached 627.50. Profit moved from 70 to 56 after credits. Both parties finished at zero with cash of 558. The migration preserved a synthetic M5 marker. Verified restoration reproduced the trial balance and a separate larger fixture reproduced 5,002 in credits. No previous migration was rewritten.

## Git checkpoints
Source branch phase-6-m6 descends from c90c8b7.

|Commit|Change|
|---|---|
|9eade2c|Plan before implementation|
|36f8c9f|Migration, CAD and recovery|
|e0df4ed|Posting engine, masters, tax and reporting|
|a783ec8|WPF navigation, forms, printing and export|
|ebdcfc5|Permissions, control accounts, corrections and synthetic tests|
|59de04b|Complete report exports, tax direction and WPF checks|

The evidence package is under Development/Phase_6_M6 and mirrored into Source/docs/Phase_6_M6 for version control. Reconstruction files and default launch settings were left alone.

## Release conditions and M7 recommendation
Keep this build out of real company profiles. Require independent tax and accounting review, live-ledger reconciliation design, role separation, load and recovery qualification, and a complete accessibility, print and DPI walkthrough. The fixed-width PDF renderer and the full-history replay strategy are concrete limitations. Recommend a separately authorized M7 focused on those issues, indexed projections checked against journal replay, structured partner addresses, document correction usability and cross-host disaster recovery. M7 has not started.

## Final results at 59de04b
|Configuration|Build warnings / errors|Domain|Application|Desktop and integration|Total passed|
|---|---|---|---|---|---|
|Debug|0 / 0|2|1|59|62 / 62|
|Release|0 / 0|2|1|59|62 / 62|

No reported failures or skips. Build elapsed 3.80 seconds Debug and 5.52 seconds Release. The desktop test runner reported 1.5715 and 1.5806 minutes respectively. See [performance results](M6_PERFORMANCE_RESULTS.md).
