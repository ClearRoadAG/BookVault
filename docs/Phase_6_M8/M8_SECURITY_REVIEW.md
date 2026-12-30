# M8 security review

## Controls reviewed

* Backup is installation-wide. The desktop exposes it only to the owner. RequireMaintenance checks the currently authenticated setup owner in storage for a configured database. Existing CorrectStatementWithoutRewritingHistory covers denial to an accountant. Recovery on a vacant target has no existing identity to authenticate. It depends on Windows profile custody and trusted media. Normal login is mandatory after recovery.
* An operator supplies a separately retained SHA-256 before recovery. The app checks the selected bytes against the manifest and supplied value. It cannot establish how the operator acquired that value. Protect both backup files. A substituted adjacent manifest or its timestamp cannot establish provenance. No network login, vendor integration, new dependency, Windows policy change or certificate installation was introduced.
* ShellViewModel sends fixed event IDs to the existing provider. Codes 9 and 10 indicate confirmed or unconfirmed backup, 11 and 12 confirmed or unconfirmed fresh recovery. EventLogProvider writes UTC, severity and code only. Paths, digest, financial values, identity, exception contents and credentials are excluded from those events. The owner receipt is selectable and may enter clipboard history. Existing ledger, correction and identity history remain in the store.
* The rotating local log can be changed by the profile owner and writes can fail. These events cannot prove independent authorization, actor identity or immutable retention. There is no outside audit sink. Protect pre-restore history independently of the rolled-back store.
* Windows reported NotSigned on the local app host. The current-user code-signing certificate query returned zero. No approved signing facility, trust distribution or separate fleet image was established. No attempt was made to weaken signature enforcement or create a trusted certificate.

## Remaining exposure

The application continues to assume trusted local storage. SQLite files, backup pairs, recovery staging, diagnostics, spool and exports require protected locations, recovery key policy and separate retention. Filesystem access bypasses application authorization. Use only trusted local files. The staging utility checks ordinary file content in a stable directory. It cannot prevent replacement after inspection or certify ACLs, alternate streams or installer behavior. The digest must come from an authenticated release record. The signer thumbprint identifies an approved certificate. Verify servicing rights and revocation policy in the actual fleet.

No independent penetration test, fresh vulnerability feed, licensing clearance, signed installer or key recovery exercise is claimed.
