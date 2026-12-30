# Isolation findings

IdentityTests.Isolation passed on the file-backed SQLite provider. Owner and Test shared Alpha. Test initially had read-only rights and could neither switch to Beta nor promote itself. A foreign role ID was rejected. Adding an Accountant membership in Beta enabled transaction edit permission only there. Calling Alpha directly while Beta was selected failed. Looking up Alpha's limit from Beta returned no record.

Removing Beta access left Alpha available. Changing custom grants took effect without signing in again. Inactive roles, expired memberships and disabled accounts denied access. A delegated company administrator could not reset the installation owner. Reset and restore invalidated previously open hosts. DatabaseTests.RawOwnership and IsolationAndConstraints independently covered M2 owner protection. No accounting workflow was used.
