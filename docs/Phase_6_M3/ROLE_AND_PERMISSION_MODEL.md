# Technical role defaults

| Role | Grants |
|---|---|
| Read-only User | company.view, customers.view, vendors.view, transactions.view, reports.view |
| Standard User | Read-only set except reports.view, plus transactions.create |
| Accountant | Read-only set plus transactions.create, transactions.edit, transactions.delete |
| Company Administrator | Accountant set plus company.manage, users.view, users.manage, roles.view, roles.manage, settings.manage |

Permission identifiers are defined centrally in Permissions.All. Each company gets independent immutable built-ins. Under Roles and permissions, choose a name, enable the role, select grants and create or save a custom role. Require company.view. To deactivate, clear Role active and save. Members lose access immediately on the next check.

Only the built-in administrator with both management grants can administer identity. Custom roles cannot acquire users.manage or roles.manage. The installation owner alone can create companies and change global accounts. The table describes technical defaults pending business approval. Accounting permissions have no accounting handlers.
