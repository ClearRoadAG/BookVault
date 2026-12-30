# Accounts

Open Account → Users and memberships. Search login or display name, optionally filter account status or removed memberships, then select a user to see status and UTC history. Usernames are immutable. Trim, Unicode Form KC and invariant uppercase produce the unique stored login. Display names and optional email remain separate. Email has no authentication or recovery role.

The installation owner can create a user with an active role and initial password. Creation and membership commit together. Save selected account changes display, email and global enabled state. Reset selected password changes the global credential and clears retry state. Both operations rotate the revocation stamp. Self-administration through these commands is denied. Change my password requires the current password.

For recovery, independently verify the person, set a fresh unique password privately, deliver it securely and have the user change it immediately. The system does not force that change. There is no unattended reset or owner backdoor. Protect the owner passphrase and recovery copies. Losing the only owner password requires an operator recovery decision.

Account deletion is absent. Remove access deactivates the membership and retains identifiers, history and other companies.
