# Sign-in and session lifecycle

```mermaid
flowchart LR
  Start --> Setup{Initialized?}
  Setup -->|No| Bootstrap
  Bootstrap --> Login
  Setup -->|Yes| Login
  Login --> KDF[Normalize and verify]
  KDF --> Check{Enabled and retry allowed?}
  Check -->|Failure| Audit[Generic failure and audit]
  Check -->|Valid| Ticket[Memory ticket]
  Ticket --> Select[Eligible company or account page]
  Select --> Guard[Revalidate stamp and current grants]
  Guard -->|Expired or invalid| Login
  Guard -->|Allowed| Work[Scoped operation]
  Work --> Guard
```

Failures for known enabled accounts start a two-second wait on failure five. Waits double to 60 seconds. Attempts during a wait do not extend it. Success or administrative reset clears the counter. Current-password failures also back off. Unknown users receive the same login error. No permanent lockout.

A host keeps user, company, stamp, start and activity timestamps in memory. UTC idle limit is 15 minutes and absolute limit eight hours. Keyboard, click and wheel activity is sampled every five seconds. Protected operations recheck immediately. No permission cache. Changing password signs out. Edits, reset, disablement and restore invalidate tickets. On shutdown the host attempts logout. A restart starts empty even after a crash.

SecurityEvents stores UTC Unix seconds, event code and applicable actor, subject, role and company IDs. Failed unknown attempts omit the attempted name. The app exposes no audit mutation API. Diagnostic files use numeric events. Audit is local, subject to restore rollback and privileged file modification.
