# Ownership and the M3 handoff

CreateAsync assigns the company GUID. Use the returned Id in an immutable CompanyContext per command. ExecuteAsync loads only that company, fails on absence and exposes a synchronous scoped session. Read Current to obtain a detached value. Never retain a session beyond the callback. Changing the profile increments Version. Currency and precision cannot be edited through Update.

VaultContext parameterizes both query filters with its owner. FindLimit uses a filtered query. AddLimit rejects another owner, empty ID or different currency before writing. The composite foreign key requires an existing owner with matching denomination. A trigger forbids reassignment. Installation-level inspection deliberately bypasses filters. Raw database access remains privileged. A valid but incorrect owner supplied directly in SQL cannot be distinguished from an intentional insert.

IsolationAndConstraints covers two companies, invisible foreign reads, rejected writes, orphan insertion, reassignment and restricted deletion. Recovery and WalAndUnrelatedInstallation check restore boundaries.

M3 must resolve the authenticated principal, verify active membership, company status and permission per command, then issue the context. Revalidate before commit where revocation matters. Cancel old work and clear selection-specific state on switch or sign-out. Publish the selected company's name to the shell only after authorization. M2 keeps the shell unselected. An ID by itself grants no proof of membership.
