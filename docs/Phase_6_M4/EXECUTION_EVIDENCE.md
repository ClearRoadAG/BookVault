# Release evidence

Selected build and test runner lines at 2a8f628.

~~~text
Build succeeded.
    0 Warning(s)
    0 Error(s)
Time Elapsed 00:00:03.22
  Passed WorkspaceTests.StartsWithoutCompany [5 ms]
Test Run Successful.
Total tests: 1
     Passed: 1
 Total time: 0.9527 Seconds
  Passed PreferenceTests.FailedWriteKeepsPreviousState [8 ms]
Test Run Successful.
Total tests: 1
     Passed: 1
 Total time: 1.2219 Seconds
  Passed ConfigurationTests.RoundTripAndRecover [92 ms]
  Passed ShellTests.StorageStatus(fixture: "drift", expected: "Incompatible") [1 s]
  Passed ShellTests.StorageStatus(fixture: "corrupt", expected: "damaged") [14 ms]
  Passed ShellTests.StorageStatus(fixture: "legacy", expected: "ready") [420 ms]
  Passed ShellTests.StorageStatus(fixture: "locked", expected: "interrupted") [88 ms]
  Passed ShellTests.StorageStatus(fixture: "valid", expected: "ready") [240 ms]
  Passed ShellTests.StorageStatus(fixture: "scale", expected: "Unsupported") [82 ms]
  Passed ShellTests.ShellDatabaseFailureAndLogging [23 ms]
  Passed IdentityTests.Statements(ext: "ofx", sgml: True) [4 s]
  Passed DatabaseTests.MigratePoliciesAndRestoreExact [5 s]
  Passed IdentityTests.Statements(ext: "qbo", sgml: True) [1 s]
  Passed DatabaseTests.OffThreadAndExclusive [1 s]
  Passed IdentityTests.Statements(ext: "qbo", sgml: False) [1 s]
  Passed IdentityTests.Statements(ext: "ofx", sgml: False) [1 s]
  Passed DatabaseTests.Measurements [2 s]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP INDEX LimitAmounts") [251 ms]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner") [186 ms]
  Passed ShellTests.WindowRendersEverySelectionAtMinimumSize [8 s]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "INSERT INTO __EFMigrationsHistory VALUES('999999',"···) [212 ms]
  Passed ShellTests.HostResolvesServicesAndRestoresStartup [16 ms]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "REAL") [354 ms]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner; CREATE TRIGGER FixedOwner"···) [223 ms]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "CASCADE") [332 ms]
  Passed DatabaseTests.RawOwnership [1 s]
  Passed IdentityTests.Isolation [5 s]
  Passed IdentityTests.RejectUnsafeAndChangedInputs [941 ms]
  Passed DatabaseTests.Availability [2 s]
  Passed DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "trigger") [78 ms]
  Passed DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "REAL") [83 ms]
  Passed IdentityTests.HistoricalRoundTrip [1 s]
  Passed IdentityTests.ReviewControls [1 s]
  Passed DatabaseTests.Recovery [2 s]
  Passed DatabaseTests.Upgrade [397 ms]
  Passed IdentityTests.IifGroups [910 ms]
  Passed DatabaseTests.Rollbacks [976 ms]
  Passed DatabaseTests.Exact [1 s]
  Passed IdentityTests.InterruptedSetupAndSessionBoundaries [1 s]
  Passed DatabaseTests.WalAndUnrelatedInstallation [1 s]
  Passed IdentityTests.UpgradeM3AndRecoverInterruptedImport [1 s]
  Passed DatabaseTests.InterruptedWriteAndReplacement [1 s]
  Passed IdentityTests.InvoiceAndStatementControls [1 s]
  Passed DatabaseTests.IsolationAndConstraints [1 s]
  Passed DatabaseTests.RollbackMidMigrationOnAmbiguousKeys [180 ms]
  Passed DatabaseTests.IntegerOrderAndSum [1 s]
  Passed IdentityTests.ImportMetrics [6 s]
 M4 | 10 | 1 | 0.39 | 0.25 | 0.46 | 0.06 | 3.96 | 19.40 | 4.29 | 0.69 | 0.13 | 1333520 |
 M4 | 10 | 2 | 0.56 | 0.38 | 0.20 | 0.06 | 8.18 | 49.75 | 4.14 | 0.80 | 0.12 | 63940024 |
 M4 | 1000 | 1 | 0.63 | 15.18 | 8.14 | 2.26 | 57.45 | 121.45 | 68.68 | 16.61 | 16.71 | 18975192 |
 M4 | 1000 | 2 | 0.59 | 12.86 | 8.59 | 3.25 | 96.89 | 157.92 | 66.58 | 19.74 | 9.89 | 13853024 |
 M4 | 10000 | 1 | 0.52 | 132.74 | 92.55 | 24.56 | 500.79 | 1238.04 | 657.34 | 332.42 | 143.89 | 5954280 |
 M4 | 10000 | 2 | 0.37 | 125.31 | 73.25 | 17.14 | 422.85 | 933.34 | 418.71 | 269.57 | 101.97 | 4467008 |
  Passed IdentityTests.ImportGuards [1 s]
  Passed IdentityTests.Workbook [866 ms]
  Passed IdentityTests.MeasurementsAndM2 [6 s]
  Passed IdentityTests.PasswordProfiles [1 s]
  Passed IdentityTests.Lifecycle [6 s]
Test Run Successful.
Total tests: 50
     Passed: 50
 Total time: 47.9164 Seconds
~~~
