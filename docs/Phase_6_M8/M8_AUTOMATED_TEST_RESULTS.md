# M8 automated test results

.NET SDK 10.0.405, runtime 10.0.16, existing local package cache and x64 Windows. Final solution runs used application a65c426 and tests f9e69c6. Synthetic temporary directories only. The earlier intermediate Debug run is excluded.

| Configuration | Build seconds | Warnings | Errors | Domain | Application | Desktop and integration | Failed | Skipped | Desktop test host |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Debug | 7.13 | 0 | 0 | 2 | 1 | 67 | 0 | 0 | 2.7175 minutes |
| Release | 5.83 | 0 | 0 | 2 | 1 | 67 | 0 | 0 | 2.7523 minutes |

The M7.1 case inventory was compared with the final runner output. All 69 cases remain. FreshRecoveryRehearsal adds wrong digest refusal, empty-target publication, session reset, two service restarts, owner login, 3.57 trial debit, clean diagnostics, occupied-target refusal and source verification. WindowRendersEverySelectionAtMinimumSize now enters the recovery gate before normal startup, rejects incomplete input without creating Vault.db and exercises the owner backup receipt.

Database coverage includes constraints, transaction rollback, drift, interrupted writes, prior upgrades, staging and lease contention. Identity and books coverage includes company isolation, role denials, exact amounts, posting races, payment identity, statement correction, historical integrity, projections and access revocation. Import fixtures include IIF, OFX, QBO, workbook and replay controls. The WPF suite exercises navigation, themes, focus metadata, layout, settings, startup failure and logging. The optional Python interruption branches were enabled. VSTest reported its existing artifact-directory fallback notice. No build warning resulted.

## Additional runs

* Test-UnsignedStaging passed equivalent-copy digest comparison, changed payload rejection and unsigned publisher rejection. Signed success, signer mismatch with a valid signature and insufficient space on an approved signed payload remain untested.
* Test-RevisionPair restored dependencies from the local cache and built both Release revisions with zero warnings and errors. Seed, update and paired rollback passed in separate test hosts. This fixture verifies actual version compatibility at the database layer.
* Extended navigation and the standalone scale run are recorded in M8_PERFORMANCE_RESULTS.md. These repeats are excluded from suite totals.

## Reproduction from Source in PowerShell 7.3 or later

Use a disposable profile, no BOOKVAULT_BACKUPS override, the existing lab restore and an unused output directory.

~~~powershell
$env:DOTNET_ROOT=(Resolve-Path ../Validation/Lab/sdk).Path
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_CLI_HOME="$pwd/.local"
$env:NUGET_PACKAGES="$pwd/.local/packages"
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:BV_TEST_PYTHON=(Get-Command python).Source
$PSNativeCommandUseErrorActionPreference=$true
foreach($cfg in 'Release','Debug') {
  dotnet build --no-restore -c $cfg -p:BaseOutputPath=bin/FinalM8/
  dotnet test --no-build --no-restore -c $cfg -p:BaseOutputPath=bin/FinalM8/ --logger 'console;verbosity=detailed'
}
dotnet publish src/BookVault.Desktop --no-build --no-restore -c Release -p:BaseOutputPath=bin/FinalM8/ -o .local/candidate8
./tools/Test-Candidate.ps1 -Folder .local/candidate8
./tools/Test-UnsignedStaging.ps1 -UnsignedFolder .local/candidate8
./tools/Test-RevisionPair.ps1
$env:BV_EXTENDED='1'
dotnet test tests/BookVault.Desktop.Tests --no-build --no-restore -c Release -p:BaseOutputPath=bin/FinalM8/ --filter FullyQualifiedName~WindowRendersEverySelectionAtMinimumSize --logger 'console;verbosity=detailed'
$env:BV_EXTENDED=$null
dotnet test tests/BookVault.Desktop.Tests --no-build --no-restore -c Release -p:BaseOutputPath=bin/FinalM8/ --filter FullyQualifiedName~ScaleBaseline --logger 'console;verbosity=detailed'
~~~

## Final suite inventory

Runner timings are rounded. Long theory arguments may be abbreviated.

| Case | Debug | Release |
|---|---:|---:|
| ConfigurationTests.RoundTripAndRecover | 139 ms | 91 ms |
| DatabaseTests.Availability | 3 s | 3 s |
| DatabaseTests.Exact | 1 s | 1 s |
| DatabaseTests.IntegerOrderAndSum | 1 s | 1 s |
| DatabaseTests.InterruptedWriteAndReplacement | 2 s | 1 s |
| DatabaseTests.IsolationAndConstraints | 1 s | 1 s |
| DatabaseTests.Measurements | 4 s | 4 s |
| DatabaseTests.MigratePoliciesAndRestoreExact | 6 s | 6 s |
| DatabaseTests.OffThreadAndExclusive | 2 s | 2 s |
| DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "REAL") | 175 ms | 146 ms |
| DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "trigger") | 173 ms | 127 ms |
| DatabaseTests.RawOwnership | 1 s | 1 s |
| DatabaseTests.Recovery | 3 s | 2 s |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "CASCADE") | 679 ms | 421 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP INDEX LimitAmounts") | 398 ms | 318 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner; CREATE TRIGGER FixedOwner"···) | 588 ms | 329 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner") | 452 ms | 276 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "INSERT INTO __EFMigrationsHistory VALUES('999999',"···) | 399 ms | 370 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "REAL") | 789 ms | 586 ms |
| DatabaseTests.RollbackMidMigrationOnAmbiguousKeys | 451 ms | 255 ms |
| DatabaseTests.Rollbacks | 1 s | 1 s |
| DatabaseTests.Upgrade | 956 ms | 640 ms |
| DatabaseTests.WalAndUnrelatedInstallation | 2 s | 1 s |
| IdentityTests.BooksAccessAndRace | 2 s | 2 s |
| IdentityTests.BooksPersistenceLoad | 10 s | 10 s |
| IdentityTests.ClearingAndRecovery | 3 s | 3 s |
| IdentityTests.CorrectStatementWithoutRewritingHistory | 2 s | 1 s |
| IdentityTests.EqualPaymentsAreDistinctAndImmutable | 1 s | 1 s |
| IdentityTests.FreshRecoveryRehearsal | 6 s | 6 s |
| IdentityTests.HistoricalRoundTrip | 3 s | 2 s |
| IdentityTests.IifGroups | 1 s | 1 s |
| IdentityTests.ImportGuards | 2 s | 2 s |
| IdentityTests.ImportMetrics | 6 s | 6 s |
| IdentityTests.IntegratedBooks | 2 s | 2 s |
| IdentityTests.InterruptedSetupAndSessionBoundaries | 1 s | 2 s |
| IdentityTests.InvoiceAndStatementControls | 1 s | 964 ms |
| IdentityTests.Isolation | 7 s | 6 s |
| IdentityTests.Lifecycle | 6 s | 7 s |
| IdentityTests.MastersRateChangeAndSettlement | 1 s | 1 s |
| IdentityTests.MeasurementsAndM2 | 6 s | 8 s |
| IdentityTests.PasswordProfiles | 1 s | 2 s |
| IdentityTests.PdfPagination | 2 ms | 2 ms |
| IdentityTests.ProjectionLoad | 135 ms | 190 ms |
| IdentityTests.RecoveryBoundaries | 2 s | 2 s |
| IdentityTests.ReferenceClerkAndSupervisor | 2 s | 2 s |
| IdentityTests.ReferenceOracle | 2 s | 2 s |
| IdentityTests.ReferenceUpgradePreservesMapping | 606 ms | 339 ms |
| IdentityTests.RejectUnsafeAndChangedInputs | 1 s | 1 s |
| IdentityTests.ReviewControls | 1 s | 1 s |
| IdentityTests.ScaleBaseline | 1 m 8 s | 1 m 10 s |
| IdentityTests.Statements(ext: "ofx", sgml: False) | 1 s | 1 s |
| IdentityTests.Statements(ext: "ofx", sgml: True) | 2 s | 2 s |
| IdentityTests.Statements(ext: "qbo", sgml: False) | 2 s | 1 s |
| IdentityTests.Statements(ext: "qbo", sgml: True) | 2 s | 1 s |
| IdentityTests.UpgradeFromBooks | 1 s | 1 s |
| IdentityTests.UpgradeFromReference | 649 ms | 513 ms |
| IdentityTests.UpgradeM3AndRecoverInterruptedImport | 1 s | 1 s |
| IdentityTests.Workbook | 962 ms | 1 s |
| PreferenceTests.FailedWriteKeepsPreviousState | 14 ms | 9 ms |
| ReferenceAmountTests.ExactOrRejected | 28 ms | 17 ms |
| ShellTests.HostResolvesServicesAndRestoresStartup | 20 ms | 23 ms |
| ShellTests.ShellDatabaseFailureAndLogging | 26 ms | 22 ms |
| ShellTests.StorageStatus(fixture: "corrupt", expected: "damaged") | 21 ms | 15 ms |
| ShellTests.StorageStatus(fixture: "drift", expected: "Incompatible") | 1 s | 1 s |
| ShellTests.StorageStatus(fixture: "legacy", expected: "ready") | 552 ms | 462 ms |
| ShellTests.StorageStatus(fixture: "locked", expected: "interrupted") | 155 ms | 75 ms |
| ShellTests.StorageStatus(fixture: "scale", expected: "Unsupported") | 132 ms | 75 ms |
| ShellTests.StorageStatus(fixture: "valid", expected: "ready") | 414 ms | 244 ms |
| ShellTests.WindowRendersEverySelectionAtMinimumSize | 30 s | 29 s |
| WorkspaceTests.StartsWithoutCompany | 10 ms | 6 ms |
