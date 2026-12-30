# Audit follow-up

|Finding|Disposition and evidence|
|---|---|
|C1 Company state|Command context implemented. No company is selected automatically. Authenticated switching and shell publication remain for M3.|
|C2 Log ambiguity|Category and level allowlist excludes framework event collisions. Information 1 start, 5 stop, 7 ready. Warning 2 preference failure, 4 unobserved task. Error 3 fatal, 6 shutdown failure, 8 storage unavailable. Only UTC, level and ID are emitted. ShellDatabaseFailureAndLogging verifies host events cannot masquerade as a failure.|
|C3 Profile root|Empty and relative roots rejected before composing stores. Logging skips an invalid root. Empty-root regression included.|
|C4 Retention|Repeated minimum-size navigation and database measurements recorded. Per-operation contexts, connections and transactions are disposed and temporary directories removed. A longer dedicated soak remains open.|
|C5 UI work|Database operations use worker threads. Closing during startup defers asynchronously. Preferences, small log writes and host startup/shutdown still have synchronous paths. Slow-profile testing remains open.|
|C6 Accessibility|Minimum-size rendered shell passed at scale 1. Mixed DPI, keyboard-only use and constrained work areas remain unverified.|
|C7 Failure paths|Coverage added for blocked storage, excluded log categories, rollback, ownership, corruption, replacement, incompatible history and recovery. Physical crash and disk exhaustion remain untested.|

The prior 34.3 MiB private-memory increase cannot be compared directly with a shared test-host sample. Navigation uses a fixed page list and no page owns a database service lifetime.
