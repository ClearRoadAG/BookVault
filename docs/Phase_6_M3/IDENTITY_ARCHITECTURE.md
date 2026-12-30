# Local identity architecture

```mermaid
flowchart TD
  W[MainWindow and IdentityPanel] --> V[IdentityViewModel]
  V --> A[IAuthentication / IAccounts / IAccess]
  V --> C[ICompanies]
  A --> L[LocalDatabase per host]
  C --> L
  L --> P[IPasswords / Argon2id]
  L --> G[Session and grant checks]
  G --> S[SQLite transaction]
  S --> E[SecurityEvents]
  S --> F[EF Core company filters and M2 integrity triggers]
```

The desktop host owns one interactive principal. Multiple hosts share persisted revocation state through SQLite. Do not share a host across independent users or use this singleton lifetime for server requests. A future backend must establish a principal per request, check authorization server-side and replace the local lease, SQLite DDL, parameter binding and recovery adapter. No PostgreSQL runtime is claimed.

Trust boundary includes the Windows profile, application binaries, database directory and backups. A principal with filesystem write access could replace the database or application. Local roles do not isolate hostile processes running as the same Windows user.
