# M6 verification record
Baseline c90c8b7 contained 57 tests. M5 reference behavior was checked against ReferenceSales, ReferenceMigration, ReferenceTests and the prior acceptance record. The reference suite runs in the full solution alongside new M6 fixtures. The only M3/M5 expectation updates change the latest migration ID. The WPF regression adds checks for six authenticated company pages.

## Reproduce in an isolated synthetic workspace
From Source with local .NET 10 SDK and the existing restored packages, run for Debug and Release.

```powershell
$dotnet = "../Validation/Lab/sdk/dotnet.exe"
foreach ($config in "Debug","Release") {
  & $dotnet build --no-restore -c $config -p:BaseOutputPath=bin/M6/
  & $dotnet test --no-build -c $config -p:BaseOutputPath=bin/M6/ --logger "console;verbosity=detailed"
}
```

Do not launch the normal desktop profile. Tests use disposable directories. The VSTest artifact-directory fallback notice was observed. No live business records or external services were used.

## Evidence map
|Test|Checks|
|---|---|
|IntegratedBooks|Hierarchy cycles, deactivation, partners, terms data, discounts, exempt and inclusive lines, component rates, effective dates, approvals, duplicate prevention, direct control denial, partial and final settlements, credits, reversal, closure, SQL immutability, PDF header and CSV value, verified restoration|
|BooksAccessAndRace|Company mismatch, missing report access, simultaneous writers, stale revision, empty second CAD company|
|UpgradeFromReference|Synthetic M5 schema and rehearsal marker retained, zero M6 events after upgrade|
|ProjectionLoad|Large synthetic directories, 20,000 ledger movements and expected income|
|BooksPersistenceLoad|15,002-event SQLite snapshot, service journal, backup, restore and credit total|
|WindowRendersEverySelectionAtMinimumSize|STA shell, navigation, company labels, loaded grids, M5 replay, theme and account workflow|
|Existing suites|Precision, permissions, archive imports, schema drift, rollback, backup, restoration and M5 reference scenarios|

The initial race test incorrectly required revision rejection on every run. The installation lease can reject a simultaneous writer earlier. The corrected assertion checks one success and an I/O lease conflict or argument rejection, followed by a separate stale revision denial and exactly one stored event.

The synthetic arithmetic oracle is in [Financial reporting](M6_FINANCIAL_REPORTING.md). Rejected M6 writes are checked by rereading the revision. This is not a power interruption simulation. Export checks do not certify viewer or printer compatibility.

## Final results at 59de04b
|Configuration|Build warnings / errors|Domain|Application|Desktop and integration|Total passed|
|---|---|---|---|---|---|
|Debug|0 / 0|2|1|59|62 / 62|
|Release|0 / 0|2|1|59|62 / 62|

No reported failures or skips. Build elapsed 3.80 seconds Debug and 5.52 seconds Release. The desktop test runner reported 1.5715 and 1.5806 minutes respectively. See [performance results](M6_PERFORMANCE_RESULTS.md).
#### Source/.local/final6
~~~
Total tests: 2
     Passed: 2
Total tests: 1
     Passed: 1
  Passed IdentityTests.ReferenceOracle [2 s]
  Passed ShellTests.WindowRendersEverySelectionAtMinimumSize [33 s]
  Passed IdentityTests.UpgradeFromReference [347 ms]
  Passed IdentityTests.ProjectionLoad [236 ms]
  Passed IdentityTests.BooksPersistenceLoad [6 s]
 M6 volume replay 184.59 reports 38.34 append 248.10 backup 990.21 verify+restore 2712.05 ms
  Passed IdentityTests.IntegratedBooks [2 s]
  Passed IdentityTests.BooksAccessAndRace [3 s]
Total tests: 59
     Passed: 59
~~~
#### Source/.local/final6r
~~~
Total tests: 2
     Passed: 2
Total tests: 1
     Passed: 1
  Passed IdentityTests.ReferenceOracle [2 s]
  Passed ShellTests.WindowRendersEverySelectionAtMinimumSize [31 s]
  Passed IdentityTests.UpgradeFromReference [406 ms]
  Passed IdentityTests.ProjectionLoad [302 ms]
  Passed IdentityTests.BooksPersistenceLoad [10 s]
 M6 volume replay 326.22 reports 75.27 append 286.24 backup 1353.74 verify+restore 3416.55 ms
  Passed IdentityTests.IntegratedBooks [2 s]
  Passed IdentityTests.BooksAccessAndRace [3 s]
Total tests: 59
     Passed: 59
~~~
