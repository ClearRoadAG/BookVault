# Posting architecture

M6 Book deserialized every company payload in revision order before validating even a two-leg journal. A second array then fed a report. Keeping that return contract makes materialization unavoidable. M7 retains Book and adds IBooks.Append for WPF. Only the committed Entry returns. The desktop adds it to its loaded snapshot and recomputes the selected report. Refresh still loads the whole book. Do not interpret commit latency as time to render the grid.

```mermaid
flowchart TD
W[BooksPanel] --> A[Append]
A --> G[Installation lease and SQLite transaction]
G --> S[Session, company, permissions and revision]
S --> I[Indexed context and number assignment]
I --> V[BuildEntry and exact validation]
V --> B[Insert immutable Books event]
B --> T[Apply posted legs to Totals and advance Projected]
T --> C[Commit then return entry]
B --> H[Historical reports from immutable events]
B --> R[Rebuild or independently reconcile]
R --> T
```

## Migration 20261230000800_Scale
Migrations 001 through 007 are unchanged. Extend the trusted catalog, schema head, historical backup recognition and fingerprint coverage. Preserve Books and ReferenceEvents in the business fingerprint. Compare pre/post business state before backfill. M6 upgrade builds totals by company. An interrupted backfill leaves derived data recoverable by explicit rebuild or next write when the watermark differs. Take the verified pre-migration snapshot first.

BookKind indexes company, numeric action and revision. BookControl indexes company, input account and action. BookNumber, BookDocument and BookParty index exact company-scoped JSON values. Do not renumber existing Work enum values. SQLite maintains these indexes on insertion. Totals has a (company, account) key and invariant decimal text. Projected has a company key and revision. They are disposable caches excluded from the authoritative fingerprint. All arithmetic runs in .NET decimal. No SQL floating-point aggregation.

ContextFor unions indexed revision keys and joins by primary key once. Posting checks the party history for credit limits. Control reservations always consult authoritative drafts. First use of a new control searches prior legs. Close, settings, active account changes, tax, draft, approval, posting, settlement and journal commands avoid general replay. Directory changes load both party histories. Opening, reversal, bank actions and account deactivation still read the company stream. Read-only snapshots compare projections automatically. Diagnose runs deeper tests. See M7_PERFORMANCE_RESULTS.md for costs and the failed initial query plan.
