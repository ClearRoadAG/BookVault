# Control report

CheckResult stores test, affected source row or group, expected source, derived value, difference, status and explanation. Difference is derived minus expected. Failed means open for operator correction. No auto-adjustment is made. Persisted reports can be inspected with the session.

| Control | Convention |
|---|---|
| Count | Input against eligible rows, then ordered readback |
| Journal | Debit and credit equality plus zero signed line net |
| Native splits | Head and signed splits offset exactly |
| Invoice | Tax-inclusive lines sum to head. TaxTotal checks line Tax |
| Currency totals | Sum Amount, Debit, Credit, Tax and Outstanding separately by type and currency. One Total per type and currency is an optional source control |
| Customer, vendor, account | One row supplies both opening and closing for a signed movement group per currency |
| Bank | Opening plus signed movement agrees with closing by institution, account and currency |

No inference of signs, payment allocation, aging, currency conversion or omitted periods. Review source scope and signs before using balances. A standalone ledger balance or group sum without a comparator remains Not verifiable. The report does not independently establish the accuracy of source exports. Test fixtures exercise mismatched tax, party balances, bank closing, journal imbalance and missing parents.
