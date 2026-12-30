# Release evidence

39 tests passed across three assemblies. See EXECUTION_EVIDENCE.md for individual results. No skips or failures. VSTest reported a fallback to a private temp directory for artifacts.

- PasswordProfiles checked salt differences, valid and invalid credentials, malformed and unbounded parameters, policy and a generated two-pass upgrade candidate. The upgrade flag was exercised. Automatic persistence on legacy sign-in was reviewed in code.
- Lifecycle checked repeat setup denial, unknown login, five failures, temporary throttle, retry, reuse, password change, restart, logout, idle expiry and event content.
- InterruptedSetupAndSessionBoundaries induced rollback after inserting the owner, retried setup, deactivated a company, exercised absolute expiry with continued activity and confirmed logout despite a failed storage lease.
- Isolation exercised two hosts, duplicate normalized usernames, role and membership changes, reset, disablement, reactivation, backup permission, restore invalidation, FK errors and uniqueness.
- WindowRendersEverySelectionAtMinimumSize used an STA dispatcher and real controls. It verified setup, two companies, switching, failed and successful login, navigation, settings, dark theme, creation of a reader, hidden administration and sign-out. It did not automate every editor, screen reader, DPI or manual keyboard sequence.

These tests establish specific behaviors on synthetic data. They are not an independent security assessment.
