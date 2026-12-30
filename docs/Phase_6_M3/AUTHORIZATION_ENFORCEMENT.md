# Enforcement

Guard verifies host ticket age, user stamp and status, exact selected company, active company, enabled unexpired membership, enabled role, company.view and requested grants. Switch validates the destination against eligible memberships. The current snapshot supplies presentation hints. A supplied ID or previous snapshot cannot authorize a command.

| Operation | Required scope |
|---|---|
| Current company or limit read | company.view, EF owner filter |
| Profile update | company.manage |
| M2 limit insertion | settings.manage and matching owner and currency |
| Member or role listing | users.view or roles.view respectively |
| Membership and role changes | Company Administrator, no self-assignment or owner reassignment |
| Global user changes | Installation owner acting in an administered company, target membership required for edits |
| Backup or replace initialized installation | Authenticated owner and M2 integrity checks |

Setup, authentication, own password change, eligibility discovery, company creation and installation diagnostics have installation scope. Company creation requires the owner. Background callers use the same protected ICompanies boundary. Do not retain callback objects, dispatch deferred work with old UI snapshots or expose raw SQLite handles. Existing empty navigation pages hold no business data. Future handlers require their own grant checks.
