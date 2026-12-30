# Validation and disposition

| Stage | Rule | Outcome |
|---|---|---|
| Input | Local fixed disk, size, extension, readable structure, decoding | Abort on invalid input |
| Projection | Unique headers and destinations, required IDs, type, names, dates, amounts, currency | Invalid or Unsupported blocks the batch |
| Relationships | One parent for each split or line, compatible kinds, equal currencies, referenced directory entries when supplied | Failed blocks |
| Duplicate review | Compare staged and historical keys, then business signature | Exact and Conflict block, Probable requires consent |
| Accounting | Explicit totals, signed lines, balances and tax where supplied | Passed, Failed or Not verifiable |
| Retention | Unmapped columns and native field inventory | Warning in Notes, inspect source values |
| Commit | Reparse, current membership, readback and report equality | Roll back on divergence |

The engine cannot establish completeness from a single export. Empty worksheets and inaccessible files never authorize a commit. Unknown native records remain visible or cause a structural failure. Currency and date settings are reviewed by the operator. Corrections belong in mappings or a separate corrected source copy.
