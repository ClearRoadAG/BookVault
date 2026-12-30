# Regression evidence
.NET SDK 10.0.405, runtime 10.0.16, local cached packages. Synthetic temporary stores. All 67 previous cases retained plus RecoveryBoundaries and CorrectStatementWithoutRewritingHistory. No failures or skips in the following runs.

| Configuration | Build | Warnings / errors | Domain | Application | Desktop/integration | Passed | Desktop host |
|---|---:|---|---:|---:|---:|---:|---|
| Debug | 9.65 s | 0 / 0 | 2 | 1 | 66 | 69 | 2.8308 Minutes |
| Release | 7.67 s | 0 / 0 | 2 | 1 | 66 | 69 | 3.2984 Minutes |

Production code 592786f. Release output Acceptance71 and Debug Final71. The later test-only commit 0c2d9c4 adds the correction form to the shell layout loop. That expanded test passed separately in both configurations. [Windows trial](M7_1_WINDOWS_COMPATIBILITY.md) includes the additional extended Release pass. VSTest emitted its existing artifact-directory fallback notice.

## Reproduction from Source
Use the existing lab SDK, local restored dependencies and trusted installed Python. The environment variables below apply to the shell process. Without BV_TEST_PYTHON the optional abrupt child exit branches do not run. They were enabled here.

~~~powershell
$env:DOTNET_ROOT=(Resolve-Path ../Validation/Lab/sdk).Path
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_CLI_HOME="$pwd/.local"
$env:NUGET_PACKAGES="$pwd/.local/packages"
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:BV_TEST_PYTHON=(Get-Command python).Source
foreach($cfg in 'Debug','Release') {
  dotnet build --no-restore -c $cfg -p:BaseOutputPath=bin/Recheck71/
  dotnet test --no-restore --no-build -c $cfg -p:BaseOutputPath=bin/Recheck71/ --logger 'console;verbosity=detailed'
}
$env:BV_EXTENDED='1'
dotnet test tests/BookVault.Desktop.Tests --no-restore --no-build -c Release -p:BaseOutputPath=bin/Recheck71/ --filter FullyQualifiedName~WindowRendersEverySelectionAtMinimumSize --logger 'console;verbosity=detailed'
~~~

During test development an initializer syntax error was corrected. The first WAL test allowed the last active reader to close and the WAL disappeared. Pinning a read transaction before the new commit made the test demonstrate the older snapshot and nonempty WAL simultaneously. The retest passed. An earlier full Release pass also succeeded before the accountant assertions were added.

## Complete passed case list
Each cell is the runner's rounded duration. Some long theory arguments are abbreviated by the runner.

| Case | Debug | Release |
|---|---:|---:|
| ConfigurationTests.RoundTripAndRecover | 92 ms | 82 ms |
| DatabaseTests.Availability | 3 s | 3 s |
| DatabaseTests.Exact | 3 s | 1 s |
| DatabaseTests.IntegerOrderAndSum | 2 s | 1 s |
| DatabaseTests.InterruptedWriteAndReplacement | 2 s | 1 s |
| DatabaseTests.IsolationAndConstraints | 2 s | 1 s |
| DatabaseTests.Measurements | 4 s | 4 s |
| DatabaseTests.MigratePoliciesAndRestoreExact | 6 s | 6 s |
| DatabaseTests.OffThreadAndExclusive | 2 s | 2 s |
| DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "REAL") | 234 ms | 248 ms |
| DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "trigger") | 169 ms | 182 ms |
| DatabaseTests.RawOwnership | 3 s | 1 s |
| DatabaseTests.Recovery | 3 s | 3 s |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "CASCADE") | 695 ms | 665 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP INDEX LimitAmounts") | 430 ms | 605 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner") | 453 ms | 795 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner; CREATE TRIGGER FixedOwner"···) | 573 ms | 556 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "INSERT INTO __EFMigrationsHistory VALUES('999999',"···) | 402 ms | 635 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "REAL") | 671 ms | 1 s |
| DatabaseTests.RollbackMidMigrationOnAmbiguousKeys | 476 ms | 316 ms |
| DatabaseTests.Rollbacks | 2 s | 1 s |
| DatabaseTests.Upgrade | 1 s | 898 ms |
| DatabaseTests.WalAndUnrelatedInstallation | 2 s | 1 s |
| IdentityTests.BooksAccessAndRace | 1 s | 3 s |
| IdentityTests.BooksPersistenceLoad | 12 s | 11 s |
| IdentityTests.ClearingAndRecovery | 6 s | 4 s |
| IdentityTests.CorrectStatementWithoutRewritingHistory | 1 s | 2 s |
| IdentityTests.EqualPaymentsAreDistinctAndImmutable | 1 s | 1 s |
| IdentityTests.HistoricalRoundTrip | 3 s | 2 s |
| IdentityTests.IifGroups | 2 s | 1 s |
| IdentityTests.ImportGuards | 1 s | 3 s |
| IdentityTests.ImportMetrics | 5 s | 10 s |
| IdentityTests.IntegratedBooks | 1 s | 2 s |
| IdentityTests.InterruptedSetupAndSessionBoundaries | 2 s | 2 s |
| IdentityTests.InvoiceAndStatementControls | 814 ms | 1 s |
| IdentityTests.Isolation | 7 s | 7 s |
| IdentityTests.Lifecycle | 5 s | 7 s |
| IdentityTests.MastersRateChangeAndSettlement | 1 s | 1 s |
| IdentityTests.MeasurementsAndM2 | 5 s | 7 s |
| IdentityTests.PasswordProfiles | 1 s | 2 s |
| IdentityTests.PdfPagination | 2 ms | 3 ms |
| IdentityTests.ProjectionLoad | 178 ms | 231 ms |
| IdentityTests.RecoveryBoundaries | 1 s | 2 s |
| IdentityTests.ReferenceClerkAndSupervisor | 3 s | 3 s |
| IdentityTests.ReferenceOracle | 3 s | 2 s |
| IdentityTests.ReferenceUpgradePreservesMapping | 509 ms | 754 ms |
| IdentityTests.RejectUnsafeAndChangedInputs | 1 s | 1 s |
| IdentityTests.ReviewControls | 2 s | 1 s |
| IdentityTests.ScaleBaseline | 1 m 15 s | 1 m 31 s |
| IdentityTests.Statements(ext: "ofx", sgml: False) | 1 s | 2 s |
| IdentityTests.Statements(ext: "ofx", sgml: True) | 4 s | 4 s |
| IdentityTests.Statements(ext: "qbo", sgml: False) | 2 s | 2 s |
| IdentityTests.Statements(ext: "qbo", sgml: True) | 2 s | 2 s |
| IdentityTests.UpgradeFromBooks | 1 s | 1 s |
| IdentityTests.UpgradeFromReference | 512 ms | 499 ms |
| IdentityTests.UpgradeM3AndRecoverInterruptedImport | 1 s | 1 s |
| IdentityTests.Workbook | 844 ms | 1 s |
| PreferenceTests.FailedWriteKeepsPreviousState | 9 ms | 11 ms |
| ReferenceAmountTests.ExactOrRejected | 14 ms | 15 ms |
| ShellTests.HostResolvesServicesAndRestoresStartup | 45 ms | 13 ms |
| ShellTests.ShellDatabaseFailureAndLogging | 22 ms | 25 ms |
| ShellTests.StorageStatus(fixture: "corrupt", expected: "damaged") | 16 ms | 14 ms |
| ShellTests.StorageStatus(fixture: "drift", expected: "Incompatible") | 1 s | 1 s |
| ShellTests.StorageStatus(fixture: "legacy", expected: "ready") | 666 ms | 532 ms |
| ShellTests.StorageStatus(fixture: "locked", expected: "interrupted") | 181 ms | 151 ms |
| ShellTests.StorageStatus(fixture: "scale", expected: "Unsupported") | 150 ms | 148 ms |
| ShellTests.StorageStatus(fixture: "valid", expected: "ready") | 415 ms | 518 ms |
| ShellTests.WindowRendersEverySelectionAtMinimumSize | 31 s | 28 s |
| WorkspaceTests.StartsWithoutCompany | 6 ms | 10 ms |
