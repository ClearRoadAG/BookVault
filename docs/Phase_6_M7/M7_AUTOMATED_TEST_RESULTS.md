# Test record and reproduction

Run from Source with the lab SDK 10.0.405 and existing restored packages. All stores are disposable. No production launcher or Windows settings changed. Set BV_TEST_PYTHON only to a trusted local Python executable for the abrupt writer exit inside ClearingAndRecovery. The recorded final runs enabled it using local Python 3.14 with SQLite 3.50.4.

```powershell
$d = '../Validation/Lab/sdk/dotnet.exe'
$env:DOTNET_CLI_HOME = $PWD.Path+'/.local'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:BV_TEST_PYTHON = (Get-Command python).Source
foreach ($config in 'Debug','Release') {
  & $d build --no-restore -c $config -p:BaseOutputPath=bin/Acceptance/
  & $d test --no-restore -c $config -p:BaseOutputPath=bin/Acceptance/ --logger 'console;verbosity=detailed'
}
$env:BV_EXTENDED = '1'
& $d test --no-restore -c Release -p:BaseOutputPath=bin/Soak/ --filter FullyQualifiedName~WindowRendersEverySelectionAtMinimumSize --logger 'console;verbosity=detailed'
```

## Evidence map
| Fixture | Evidence |
|---|---|
| IntegratedBooks | Existing lifecycle, controls, approvals, credits, reversals, closure, immutable SQL, invoice PDF, recovery and independent diagnosis |
| BooksAccessAndRace | Two instances compete and a separate eight-command race has one successful journal at the expected revision. Clerk and cross-company access refused |
| UpgradeFromReference, UpgradeFromBooks | M5 marker and M6 catalog with a preserved customer and automatic projection backfill. The M6 fixture removes M7 additions only from a disposable store |
| ScaleBaseline | 110,002 events, exact report counts, projection rebuild, journal, verified recovery, zero diagnostic issues and compatibility append |
| ClearingAndRecovery | CSV, bank, signed partial and automatic clearing, undo and duplicate denial, closure, number allocation, tampered projection detection, abrupt termination, backup corruption and restored login |
| MastersRateChangeAndSettlement | Address, contacts, registration collision, duplicate name, province mismatch, tax boundary, half-cent, credit, payment, repeated post denial |
| PdfPagination, WindowRendersEverySelectionAtMinimumSize | PDF structure, rejection of unsupported text, keyboard targets, automation names, size simulations, shell lifecycle, theme change and navigation |

Early trials found a USD test company incorrectly used for Canadian rounding, a keyboard assertion that overlooked composite controls and an extended-run harness deadline shorter than 60 passes. Corrected the fixture, checked focusable descendants and increased only the extended deadline to 900 seconds. The default test still has a 180 second deadline. VSTest emitted its existing artifact-directory fallback notice.

## Final builds and tests

| Configuration | Build | Domain | Application | Desktop and integration | Total |
|---|---|---:|---:|---:|---:|
| Debug | 8.02 s, 0 warnings, 0 errors | 2 | 1 | 64 | 67 passed |
| Release | 7.51 s, 0 warnings, 0 errors | 2 | 1 | 64 | 67 passed |

No failed or skipped tests in either final run. Desktop test-host elapsed times were 2.9523 minutes Debug and 3.1885 minutes Release. The separate extended shell test passed. M6 had 62 tests. The five added tests are UpgradeFromBooks, ScaleBaseline, ClearingAndRecovery, MastersRateChangeAndSettlement and PdfPagination. The earlier tests are retained with updated schema expectations and additional assertions.

## Recorded case timings
Durations are VSTest display values, rounded by the runner. Concurrent fixtures can affect them.

| Case | Debug | Release |
|---|---:|---:|
| ConfigurationTests.RoundTripAndRecover | 150 ms | 117 ms |
| DatabaseTests.Availability | 3 s | 3 s |
| DatabaseTests.Exact | 2 s | 1 s |
| DatabaseTests.IntegerOrderAndSum | 1 s | 1 s |
| DatabaseTests.InterruptedWriteAndReplacement | 1 s | 1 s |
| DatabaseTests.IsolationAndConstraints | 1 s | 1 s |
| DatabaseTests.Measurements | 3 s | 3 s |
| DatabaseTests.MigratePoliciesAndRestoreExact | 7 s | 7 s |
| DatabaseTests.OffThreadAndExclusive | 2 s | 1 s |
| DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "REAL") | 266 ms | 112 ms |
| DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "trigger") | 168 ms | 177 ms |
| DatabaseTests.RawOwnership | 1 s | 2 s |
| DatabaseTests.Recovery | 3 s | 3 s |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "CASCADE") | 382 ms | 513 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP INDEX LimitAmounts") | 343 ms | 360 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner") | 292 ms | 343 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner; CREATE TRIGGER FixedOwner"···) | 243 ms | 544 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "INSERT INTO __EFMigrationsHistory VALUES('999999',"···) | 302 ms | 445 ms |
| DatabaseTests.RejectDriftIncludingRehashedBackups(change: "REAL") | 410 ms | 539 ms |
| DatabaseTests.RollbackMidMigrationOnAmbiguousKeys | 290 ms | 186 ms |
| DatabaseTests.Rollbacks | 1 s | 1 s |
| DatabaseTests.Upgrade | 896 ms | 574 ms |
| DatabaseTests.WalAndUnrelatedInstallation | 2 s | 2 s |
| IdentityTests.BooksAccessAndRace | 2 s | 2 s |
| IdentityTests.BooksPersistenceLoad | 12 s | 12 s |
| IdentityTests.ClearingAndRecovery | 4 s | 3 s |
| IdentityTests.EqualPaymentsAreDistinctAndImmutable | 1 s | 991 ms |
| IdentityTests.HistoricalRoundTrip | 3 s | 3 s |
| IdentityTests.IifGroups | 1 s | 1 s |
| IdentityTests.ImportGuards | 2 s | 2 s |
| IdentityTests.ImportMetrics | 6 s | 6 s |
| IdentityTests.IntegratedBooks | 2 s | 2 s |
| IdentityTests.InterruptedSetupAndSessionBoundaries | 2 s | 1 s |
| IdentityTests.InvoiceAndStatementControls | 975 ms | 981 ms |
| IdentityTests.Isolation | 6 s | 7 s |
| IdentityTests.Lifecycle | 5 s | 7 s |
| IdentityTests.MastersRateChangeAndSettlement | 1 s | 1 s |
| IdentityTests.MeasurementsAndM2 | 6 s | 7 s |
| IdentityTests.PasswordProfiles | 1 s | 2 s |
| IdentityTests.PdfPagination | 2 ms | 2 ms |
| IdentityTests.ProjectionLoad | 191 ms | 170 ms |
| IdentityTests.ReferenceClerkAndSupervisor | 3 s | 3 s |
| IdentityTests.ReferenceOracle | 2 s | 2 s |
| IdentityTests.ReferenceUpgradePreservesMapping | 395 ms | 425 ms |
| IdentityTests.RejectUnsafeAndChangedInputs | 1 s | 1 s |
| IdentityTests.ReviewControls | 1 s | 1 s |
| IdentityTests.ScaleBaseline | 1 m 27 s | 1 m 37 s |
| IdentityTests.Statements(ext: "ofx", sgml: False) | 2 s | 1 s |
| IdentityTests.Statements(ext: "ofx", sgml: True) | 5 s | 4 s |
| IdentityTests.Statements(ext: "qbo", sgml: False) | 2 s | 1 s |
| IdentityTests.Statements(ext: "qbo", sgml: True) | 2 s | 3 s |
| IdentityTests.UpgradeFromBooks | 1 s | 2 s |
| IdentityTests.UpgradeFromReference | 451 ms | 364 ms |
| IdentityTests.UpgradeM3AndRecoverInterruptedImport | 1 s | 1 s |
| IdentityTests.Workbook | 839 ms | 1 s |
| PreferenceTests.FailedWriteKeepsPreviousState | 29 ms | 16 ms |
| ReferenceAmountTests.ExactOrRejected | 19 ms | 15 ms |
| ShellTests.HostResolvesServicesAndRestoresStartup | 46 ms | 23 ms |
| ShellTests.ShellDatabaseFailureAndLogging | 28 ms | 29 ms |
| ShellTests.StorageStatus(fixture: "corrupt", expected: "damaged") | 22 ms | 17 ms |
| ShellTests.StorageStatus(fixture: "drift", expected: "Incompatible") | 1 s | 1 s |
| ShellTests.StorageStatus(fixture: "legacy", expected: "ready") | 485 ms | 493 ms |
| ShellTests.StorageStatus(fixture: "locked", expected: "interrupted") | 79 ms | 94 ms |
| ShellTests.StorageStatus(fixture: "scale", expected: "Unsupported") | 88 ms | 104 ms |
| ShellTests.StorageStatus(fixture: "valid", expected: "ready") | 333 ms | 362 ms |
| ShellTests.WindowRendersEverySelectionAtMinimumSize | 28 s | 32 s |
| WorkspaceTests.StartsWithoutCompany | 7 ms | 6 ms |
