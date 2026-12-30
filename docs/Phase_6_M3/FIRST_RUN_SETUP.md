# First run

Control access to the Windows profile before opening BookVault, especially when upgrading M2 data. The person controlling that profile during initial setup can claim the existing companies. There is no separate proof of legal ownership.

Enter a unique login, display name and password. New installations also request a company. The desktop form creates US, USD with two decimal places, UTC, January 1 profiles. Base currency is fixed by M2. Use only appropriate synthetic profiles until broader provisioning is reviewed. For existing companies leave the new company field empty to avoid creating another one.

A single transaction creates the owner, singleton Setup row, audit and scoped roles and memberships. Existing users or completed setup prevent repeat initialization. Failure before commit rolls back. Reopen and retry. After commit use ordinary sign-in even if automatic sign-in was interrupted. No default credentials ship.
