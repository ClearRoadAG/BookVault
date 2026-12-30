# Accounting performance
[Scale results](M7_1_PERFORMANCE_COMPARISON.md) use the same logical journals, masters and report assertions. All calculations remain decimal. No cross-request cache was added.

| Operation | Work retained and removed |
|---|---|
| Full Book | Still returns complete immutable history. Accumulate signed totals directly instead of grouping every leg into intermediate collections. Check both key sets and watermark |
| Incremental append | Existing BookKind, BookNumber, BookDocument, BookParty and BookControl plus company/revision key limit ordinary validation. Transaction still includes authorization, expected head, insert and projection |
| Rebuild | Stream revision, action and leg JSON in company revision order. No full Entry array or group of all legs. Derived state scales with accounts plus one entry |
| Trial, balance sheet and profit | Accumulate dated account balances directly without retaining a per-leg lookup. P&L excludes activity before from |
| Customer/vendor balances | Filter due changes before sorting and avoid unrelated account ledger. No new stored party balances |
| Account detail, taxes and history | Filter selected account before lookup. Tax and history avoid unused account materialization |

A complete report still scans the supplied snapshot. Compatibility writes, bank validation, deactivation, openings and reversals can still require all history. Desktop snapshots still copy the event array and UI rendering is separate. Reports use transaction dates for activity and current master labels. A historical trial does not reconstruct historical contact data. No claim of constant-time reporting or of timing 100,000 individually authorized writes.

## Canadian tax and financial policy boundary
* Technical assertions in MastersRateChangeAndSettlement include a CAD 0.30 taxable line with 15% on 31 March 2025 and 14% on 1 April. Totals 0.35 and 0.34 demonstrate half-cent rounding and date selection. Ontario use of the Nova Scotia code fails. IntegratedBooks checks mixed components and dated history, 677.50 on both trial sides, 627.50 on both balance sheet sides and an account opening of 558. Draft charges, posted copies and reversal values are untouched. No retrospective recomputation.
* [CRA rates and place of supply](https://www.canada.ca/en/revenue-agency/services/tax/businesses/topics/gst-hst-businesses/charge-collect-which-rate.html) confirms Nova Scotia HST became 14% on 1 April 2025 and identifies transition exceptions. [CRA RC4022](https://www.canada.ca/en/revenue-agency/services/forms-publications/publications/rc4022/general-information-gst-hst-registrants.html) supports rounding GST/HST up at half a cent and permits aggregation for same-rate items.
* Obtain professional confirmation for supply and payment dates, exemption versus zero rating, jurisdiction, PST and QST scope, recoverable input tax, inclusive allocation, per-line versus aggregate rounding, proportional credits, FX, opening balances, close and reconciliation correction approval. A dated rate lookup is insufficient to decide a transition case. No filing facility or professional approval.
