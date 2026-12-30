# Known limitations

- One synthetic service invoice per run with one customer ID, one currency, one period, three accounts, zero openings and no tax. No live ledger, customer master, general allocation engine, credits, fiscal calendar or statutory reports.
- The first saved statement freezes receipts and reversals, even on a discrepancy. Use another statement ID to correct lines. If a receipt itself needs correction after matching, preserve the run and repeat in a new one. Closed runs cannot reopen.
- Read shows the latest revision. Replaying an earlier statement does not supersede a later one. History is available in the panel. There is no separate statement export or historical cutoff selector.
- Each run is capped at 1,000 events. Details are limited to 4,096 characters. Large histories, hostile input, physical power interruption, cross-machine recovery, keyboard-only workflows and high DPI remain unqualified.
- M4 historical format and mapping restrictions, M3 trust conditions and prior deployment gates remain. O01–03 and O04/06/08/09 require owner decisions before broader use. No other M6 branch is selected.
