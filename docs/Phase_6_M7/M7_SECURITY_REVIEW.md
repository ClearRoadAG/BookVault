# Security and identity review

The independent BookVault password, role and session services remain in use. No Intuit integration, network service or Windows policy change. Sessions recheck enabled status and stamp. Idle and absolute limits in Authentication.cs are 900 and 28,800 seconds. Restore invalidates tickets and changes stored stamps. The installation lease serializes storage access and the SQLite transaction binds authorization, current company, revision and append. A different instance may have to refresh after contention.

| Operation | Existing rights required beyond active company access |
|---|---|
| Read, diagnose and base gate for all writes | transactions.view, customers.view, vendors.view, reports.view |
| Invoice, bill and payment | transactions.create |
| Approve, post, credit, journal | transactions.edit |
| Bank administration, matching and completion, master changes, numbering, reversal, close, rebuild | company.manage |
| Configured live backup or replacement | setup owner and installation checks |

Every financial and reconciliation command captures actor, UTC timestamp and revision in Books. An independent second approver is not enforced. Rebuilding disposable totals does not append a financial event. No new credentials or payload logging. Timing evidence uses synthetic data. Source details, search, PDF, print and CSV can expose names, contacts, addresses, statement IDs and tax details. Treat outputs as sensitive. The complete report gate is deliberately broad and may exclude clerks.

Database files and backups remain readable to anyone with sufficient filesystem rights. SQLite triggers, schema checks, fingerprints and adjacent SHA-256 metadata offer no independent protection against a privileged replacement. Restoring into a fresh location relies on file custody. No assurance of encrypted backups, restrictive deployed ACLs or off-device key recovery was established. Require an approved access, encryption, offline retention and restore policy before real use. See [Canadian Centre for Cyber Security backup guidance](https://www.cyber.gc.ca/en/guidance/back-and-encrypt-data). Review installer signing, dependencies, recovery authority, log retention, endpoint configuration and least privilege in a clean environment.
