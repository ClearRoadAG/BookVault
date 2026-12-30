# Reproduction and evidence

Run from Source in PowerShell. The local feed used copies of existing Validation/Lab/packages nupkg files and the existing Source cache. No SDK installation or external database was required.

```powershell
$env:DOTNET_ROOT = (Resolve-Path ../Validation/Lab/sdk).Path
$env:DOTNET_CLI_HOME = "$pwd/.local"
$env:NUGET_PACKAGES = "$pwd/.local/packages"
$dot = "$env:DOTNET_ROOT/dotnet.exe"
New-Item -ItemType Directory -Force .local | Out-Null
Get-ChildItem ../Validation/Lab/packages -Recurse -Filter *.nupkg | Copy-Item -Destination .local
& $dot restore --source .local -p:NuGetAudit=false
& $dot test -c Release --no-restore --logger "console;verbosity=detailed"
```

The cached packages include previously restored test dependencies. A clean machine needs a complete approved feed. Dependency advisory checks were disabled for the offline restore. Run a fresh dependency review before distribution.

Release compiled and passed 17 of 17 tests. Domain 1, Application 1 and Desktop 15 including 11 SQLite tests. Desktop test run 8.9439 seconds. The runner reported a temporary artifacts directory fallback. Debug copying failed with MSB3027/MSB3021 because earlier assemblies were in use. The existing process was left alone.

|Tests|Observed result|
|---|---|
|IsolationAndConstraints, Exact, IntegerOrderAndSum|Passed owner filters, foreign keys, strict integer storage, checked scale, equality, rounding, SQL order and aggregation|
|Rollbacks, Availability, OffThreadAndExclusive, InterruptedWriteAndReplacement|Passed commit, rollback, cancellation, concurrency, busy file recovery, uncommitted close and replacement checks|
|Upgrade|Passed failure, preservation, test downgrade, retry, staged older recovery and incompatible version rejection|
|Recovery, WalAndUnrelatedInstallation|Passed backup, digest and structural damage checks, empty-target and existing-target restore, WAL and unrelated-data safeguards|
|Measurements|Passed 250 inserts, 200 reads and recovery|
|Remaining six tests|Passed workspace, preferences, configuration, host, unavailable database, logging and WPF rendering|

Each SQLite fixture creates its own temporary directory and deletes it recursively on disposal. No actual profile database was opened. WPF tests instantiate the host and rendered window. They do not execute an installed application upgrade.
