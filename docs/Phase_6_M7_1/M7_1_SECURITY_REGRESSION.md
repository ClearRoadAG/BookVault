# Security regression
Authentication.cs checks enabled state, user stamp, backwards time, 900-second idle and 28,800-second absolute limits. Passwords.cs uses Bouncy Castle Argon2id v19, 65,536 KiB, three passes, one lane, random 16-byte salt and 32-byte result. The prior two-pass profile is recognized for upgrade. No plaintext storage added. EventLogProvider ignores formatted messages, scopes and exceptions.

| Test | Boundary |
|---|---|
| PasswordProfiles, Lifecycle, InterruptedSetupAndSessionBoundaries | Hash policy, legacy handling, user changes, expiry and session invalidation |
| Isolation, BooksAccessAndRace | Membership and current company, refusal of another company's books, diagnosis and rebuild. A clerk cannot void |
| CorrectStatementWithoutRewritingHistory | Accountant can read the statement but cannot void, rebuild or back up |
| IntegratedBooks, MastersRateChangeAndSettlement | Immutable records, balanced entries, repeated post denial, closure and historical calculations |
| Recovery, WalAndUnrelatedInstallation, RecoveryBoundaries | Verification, replacement restrictions and fresh authentication |
| ShellDatabaseFailureAndLogging | Desktop diagnostic handling |

Books writes use transactions.view, reports.view, customers.view and vendors.view plus the action-specific permission. Journals require transactions.edit. Bank administration and rebuild use company.manage. Live configured backup and replacement require the setup owner. File verification is separate, and restoring to an empty path depends on trusted custody. Stamp rotation revokes old tickets, but restoring also brings back the backup's password and role state. Review disabled users and rotate credentials before access.

Audit evidence is local. No independent immutable archive or dual approval. File controllers can replace data and hashes. No production security certification. See the [case record](M7_1_AUTOMATED_TEST_RESULTS.md) and [file assessment](M7_1_DATABASE_SECURITY.md).
