# Security and integrity
```mermaid
flowchart LR
  W[WPF company workspace] --> G[IBooks.Book and session guard]
  G --> T[SQLite transaction and revision check]
  T --> V[Validate state, amounts, dates and balance]
  V --> E[Append Books event]
  E --> R[Company projections]
  E --> B[Fingerprint and verified backup]
```

Migration 20261230000700_Books extends CurrencyScale for CAD and creates STRICT Books keyed by Company and Revision. Company and Actor reference Companies and Users. At is Unix UTC seconds. Payload is JSON containing the command, actor, timestamp, signed legs, charges, party snapshot and balance effect. Triggers reject duplicate replacement, updates and deletes. Prior migrations remain intact. Upgrade compares fingerprints and preserves a before-migration backup. Recovery recognizes M5 and includes Books in the M6 fingerprint.

Every full snapshot requires company.view, transactions.view, customers.view, vendors.view and reports.view for the active company. Drafts and payments additionally need transactions.create. Approval, posting, credits and journals need transactions.edit. Other writes need company.manage. Standard User lacks reports.view and cannot use the unified books. Accountant can process documents. Company administrators maintain masters, close and reverse. No enforced two-person rule.

Each write uses the existing local lease and atomic database transaction. Stale revisions fail. Review History before retrying uncertain writes. Values use decimal with Money.Encode range and precision checks. No SQLite floating point arithmetic. The database owner remains trusted. SQL triggers cannot protect against privileged file replacement. Restore checks schema and fingerprints but does not independently reconstruct every business event. Never open a real company for validation.
