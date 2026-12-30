# Standalone database architecture

M2 implements Phase 5.2 D01–06 for one trusted Windows profile, one local installation database and one writer. The profile root is LocalApplicationData/BookVault. Data/Vault.db and Backups are siblings. Empty or relative profile paths fail closed. Keep both directories on local, unsynchronized storage. UNC paths are rejected. Mapped drives and reparse points require operator review.

- Domain defines Company, CompanyProfile and Money. Application owns IDatabase, ICompanies, CompanyContext and ICompanyOperation. Neither assembly references EF, WPF or SQLite.
- Infrastructure.Persistence.AddVault registers one LocalDatabase coordinator under both service contracts. Each call creates and disposes unpooled provider objects. No context belongs to the shell, navigation or a singleton cache. Replace the coordinator and migrations together for a future server provider.
- Desktop.App shows MainWindow before starting initialization. The header reports checking, ready with a count, or unavailable. Settings remain accessible. Closing during initialization waits asynchronously for completion. Ordinary preferences stay in preferences.json.
- CheckAsync rechecks installation identity, migration head, schema shape, integrity and references. Initialization also probes an EF read. Recoverable file, JSON and provider failures surface through StorageException. Invalid input and callback failures propagate to the caller. The shell suppresses exception details in its public status and event log.

Run the commands in AUTOMATED_DATABASE_TEST_RESULTS.md. Release is the verified configuration. Trusted local storage provides no protection from a malicious Windows account owner.
