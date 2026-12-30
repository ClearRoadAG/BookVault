# Execution ledger

Final Release suite at 3910d67 using implementation 29f03b1 passed 34/34 (Domain 1, Application 1, Desktop 32). No failing tests. See final-tests.log. tests.log is the earlier 31-test run. The extended rendered test separately passed 1/1 in shell.log. Tests use temporary local SQLite files and synthetic profiles. No software installation, user database access or Windows security changes were required.

From Source in PowerShell using the existing offline SDK:

    $env:DOTNET_ROOT=(Resolve-Path ../Validation/Lab/sdk).Path
    $env:PATH="$env:DOTNET_ROOT;$env:PATH"
    $env:DOTNET_CLI_HOME="$pwd/.local"
    $env:NUGET_PACKAGES="$pwd/.local/packages"
    $env:BOOKVAULT_BACKUPS=$null
    dotnet restore --source .local
    dotnet test -c Release --no-restore --logger "console;verbosity=detailed"
    $env:BV_EXTENDED=1
    dotnet test tests/BookVault.Desktop.Tests -c Release --no-build --filter FullyQualifiedName~WindowRendersEverySelectionAtMinimumSize --logger "console;verbosity=detailed"
    dotnet build -c Debug --artifacts-path "$pwd/.local/debug622" --source .local

Standard Debug build encountered locked Desktop DLLs (debug-build.log). The isolated build passed with zero warnings and errors (debug-isolated.log). Do not assume the existing Debug launcher has been refreshed. No running desktop was closed.

## Independent harness provenance

Raw logs and source variants are in Development/Phase_6_2_2. Original probes are unchanged in Phase_6_2_1/probe. To replay use a fresh ignored Source/.local/audit622 directory. Copy audit.csproj there and change its ../lab project prefix to ../.. for this layout. Copy the selected source there as Program.cs. Restore with dotnet restore .local/audit622 --source .local then run dotnet run --project .local/audit622 -c Release --no-restore. Use SHORT_PROBE=1 only for the short scenarios. The probes create and terminate their own workers. Nullable warnings in the external console probe are separate from assertion results.

|Evidence|Source and interpretation|
|---|---|
|before.log|Original Program.cs at 9c53100. Successful bypass and .92 are failures of M2.|
|isolated.log|extended.cs.txt with SHORT_PROBE=1. Original isolated attacks now expect rejection. Same financial input then runs on a supported fresh file.|
|exploratory.log|exploratory.cs.txt from first-drift.cs.txt, expecting rejection of both combined alterations.|
|retest.log|retest.cs.txt from full.cs.txt. Expected current ID changed to Integrity and inert trigger must fail. Historical label v2 preserved refers to legacy profile preservation. Future-history check here still has inert trigger drift. The isolated xUnit theory checks future history separately.|
|full.log|extended.cs.txt without short mode, pinned WAL reader and 30 blocks.|
|comparison.log|comparison.cs.txt separates workload types.|

The old USD/8 success case now uses synthetic TST/8 with separate USD/8 rejection. The Upgrade test creates its v1 fixture directly without destructive downgrade. An intermediate build hit an IDatabase namespace ambiguity fixed in 26c8986 before the successful full runs. This is an engineering rerun of independent fixtures, not a separate external sign-off.
