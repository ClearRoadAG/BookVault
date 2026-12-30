# Architecture and lifecycle

```mermaid
flowchart LR
  W[WPF Data Import] --> A[IImports in Application]
  A --> D[LocalDatabase coordinator]
  D --> G[M3 ticket and scoped grant]
  D --> R[IAdapter collection]
  R --> T[Delimited and Open XML tables]
  R --> I[IIF lists and groups]
  R --> B[Web Connect and OFX]
  R --> N[Raw to HistoricalRow]
  N --> V[Normalization and validation]
  V --> K[Company keys and signatures]
  K --> C[Reconcile]
  C --> P[Preview]
  D --> S[(SQLite via existing transaction)]
  S --> H[Verified recovery snapshot]
```

```mermaid
flowchart TD
  A[Authorize and read local source] --> B[Select worksheet and map]
  B --> C[Validate and estimate totals]
  C --> D{Review}
  D -->|Resolve| B
  D -->|Explicit confirmation| E[Reparse and compare under write lock]
  E --> F[Insert receipt and set savepoint]
  F --> G[Insert rows and verify readback]
  G -->|Valid| H[Recheck actor and commit]
  G -->|Cancelled or failed| I[Rollback records]
  I --> J[Keep outcome if transaction remains usable]
  E -->|Changed| C
```

Application defines the contract, mapping profile, historical kinds and preview. Infrastructure registers readers with AddVault. A new adapter implements Handles and Parse, emits raw fields and optional canonical fields, and needs its own fixture and chooser entry. The coordinator owns access, file identity, review and storage. UI uses an ImportViewModel for grid projections and code-behind for file dialogs and async command handlers, following IdentityPanel.

The historical store is an audit archive. It creates no payable, receivable, live company or journal posting. A parent reference identifies a source group within the same import. SQLite STRICT tables use a composite company/session foreign key, company/key uniqueness and a separate nonunique signature index. The EF migration follows Identity and extends the trusted catalog. No external provider is required.
