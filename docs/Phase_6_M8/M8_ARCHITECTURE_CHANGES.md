# M8 architecture changes

App recognizes --recover and resolves the normal host, preferences and MainWindow. MainWindow places RecoveryPanel in the existing themed gate before database initialization, setup, session timers or workspace navigation. The panel uses the native file selector, keyboard access keys, a labelled digest field, a scrollable layout and default-No confirmation. It blocks normal window closing while the operation runs. Reopening normally is deliberate.

IdentityPanel uses the existing busy form, owner session and IDatabase singleton. Create and verify run asynchronously. The receipt is cleared on rendering and the session is checked again before revealing it. Existing navigation, search, filters, reports, tables, import adapters, role definitions and financial services remain unchanged.

IDatabase adds RecoverFreshAsync. Both recovery paths share LocalDatabase.RestoreCore and Install. LocalDatabase.Run supplies the existing semaphore and exclusive installation lease. Existing-target protection is enforced within the lease. The final fresh file move does not overwrite.

PowerShell tools are offline lab utilities outside the desktop process. Test-Candidate uses an ordinally sorted inventory of SHA-256 plus relative path, joined with LF and hashed as UTF-8. Inspection reports PE architecture, signature and staging volume capacity. Verification additionally requires independent ExpectedDigest, PublisherThumbprint and RequiredFreeBytes. A terminating error is failure even when inventory was printed. The utility never starts the payload. Check the actual installer, runtime, supported version pair, protected staging and other volumes separately.
