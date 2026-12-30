# Release execution evidence

Selected console lines from the final build and solution test run.

```text

Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:03.01
Test run for C:\Users\User\Documents\ChatGPT\BookVault\Source\tests\BookVault.Domain.Tests\bin\Release\net10.0\BookVault.Domain.Tests.dll (.NETCoreApp,Version=v10.0)
  Passed WorkspaceTests.StartsWithoutCompany [5 ms]
Test Run Successful.
Total tests: 1
     Passed: 1
 Total time: 0.9889 Seconds
Test run for C:\Users\User\Documents\ChatGPT\BookVault\Source\tests\BookVault.Application.Tests\bin\Release\net10.0\BookVault.Application.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\Users\User\Documents\ChatGPT\BookVault\Source\tests\BookVault.Desktop.Tests\bin\Release\net10.0-windows\BookVault.Desktop.Tests.dll (.NETCoreApp,Version=v10.0)
  Passed PreferenceTests.FailedWriteKeepsPreviousState [14 ms]
Test Run Successful.
Total tests: 1
     Passed: 1
 Total time: 1.1942 Seconds
  Passed ConfigurationTests.RoundTripAndRecover [82 ms]
  Passed ShellTests.StorageStatus(fixture: "drift", expected: "Incompatible") [1 s]
  Passed ShellTests.StorageStatus(fixture: "corrupt", expected: "damaged") [13 ms]
  Passed ShellTests.StorageStatus(fixture: "legacy", expected: "ready") [382 ms]
  Passed ShellTests.StorageStatus(fixture: "locked", expected: "interrupted") [89 ms]
  Passed ShellTests.StorageStatus(fixture: "valid", expected: "ready") [189 ms]
  Passed ShellTests.StorageStatus(fixture: "scale", expected: "Unsupported") [100 ms]
  Passed ShellTests.ShellDatabaseFailureAndLogging [22 ms]
  Passed DatabaseTests.MigratePoliciesAndRestoreExact [5 s]
METRIC navigation 0 148925840 managed 439480320 private 557481984 ws 671 handles
METRIC navigation 1 148934040 managed 384249856 private 502468608 ws 673 handles
  Passed DatabaseTests.OffThreadAndExclusive [1 s]
METRIC navigation 2 148939848 managed 337559552 private 456249344 ws 671 handles
DPI scale 1
  Passed ShellTests.WindowRendersEverySelectionAtMinimumSize [7 s]
  Passed ShellTests.HostResolvesServicesAndRestoresStartup [118 ms]
  Passed IdentityTests.Isolation [10 s]
  Passed DatabaseTests.Measurements [2 s]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP INDEX LimitAmounts") [171 ms]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner") [193 ms]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "INSERT INTO __EFMigrationsHistory VALUES('999999',"···) [163 ms]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "REAL") [334 ms]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "DROP TRIGGER FixedOwner; CREATE TRIGGER FixedOwner"···) [178 ms]
  Passed DatabaseTests.RejectDriftIncludingRehashedBackups(change: "CASCADE") [296 ms]
  Passed IdentityTests.InterruptedSetupAndSessionBoundaries [1 s]
  Passed DatabaseTests.RawOwnership [1 s]
  Passed DatabaseTests.Availability [2 s]
  Passed DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "trigger") [83 ms]
  Passed DatabaseTests.OriginalPoliciesDriftRejectedBeforeUpgrade(kind: "REAL") [84 ms]
  Passed DatabaseTests.Recovery [2 s]
  Passed DatabaseTests.Upgrade [366 ms]
  Passed IdentityTests.MeasurementsAndM2 [6 s]
 M3 migration 86.26 ms
 M3 hash 483.60 ms
 M3 verify 347.01 ms
 M3 login 351.19 ms
 M3 switch 16.58 ms
 M3 authorization 3.04 ms
 M3 members 2.15 ms
 M3 roles 2.08 ms
 M3 managed 7531936 to 7528032 bytes
 M3 migration 89.58 ms
 M3 hash 423.00 ms
 M3 verify 407.94 ms
 M3 login 435.64 ms
 M3 switch 19.66 ms
 M3 authorization 2.27 ms
 M3 members 2.19 ms
 M3 roles 2.34 ms
 M3 managed 7549968 to 7584008 bytes
 M3 migration 97.56 ms
 M3 hash 361.24 ms
 M3 verify 397.27 ms
 M3 login 386.90 ms
 M3 switch 14.91 ms
 M3 authorization 2.19 ms
 M3 members 2.45 ms
 M3 roles 2.45 ms
 M3 managed 78378504 to 78365664 bytes
  Passed DatabaseTests.Rollbacks [1 s]
  Passed DatabaseTests.Exact [1 s]
  Passed IdentityTests.PasswordProfiles [2 s]
  Passed DatabaseTests.WalAndUnrelatedInstallation [1 s]
  Passed DatabaseTests.InterruptedWriteAndReplacement [1 s]
  Passed DatabaseTests.IsolationAndConstraints [1 s]
  Passed DatabaseTests.RollbackMidMigrationOnAmbiguousKeys [209 ms]
  Passed DatabaseTests.IntegerOrderAndSum [977 ms]
  Passed IdentityTests.Lifecycle [6 s]
Test Run Successful.
Total tests: 37
     Passed: 37
 Total time: 28.8496 Seconds
```
