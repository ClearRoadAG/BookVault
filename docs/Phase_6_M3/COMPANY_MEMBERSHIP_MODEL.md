# Company membership

```mermaid
erDiagram
  Users ||--o| Setup : owns
  Users ||--o{ Members : joins
  Companies ||--o{ Members : scopes
  Companies ||--o{ Roles : defines
  Roles ||--o{ Members : assigns
  Roles ||--o{ Grants : includes
  Users o|--o{ SecurityEvents : actor
  Companies o|--o{ SecurityEvents : context
  Companies ||--o{ Limits : owns
```

Members has primary key (Company, User), enabled flag, created and modified seconds, optional exclusive expiry and editor. The UI accepts a UTC date with access ending at the start of that date. The role foreign key includes Company. A single role avoids ambiguous unions. Create a custom role for a different combination.

Add existing users by normalized login. Removing access soft-disables one row. Reassign to reactivate. No permission follows a user between companies. The owner receives a protected administrator membership in existing companies during initialization and each company created afterward.
