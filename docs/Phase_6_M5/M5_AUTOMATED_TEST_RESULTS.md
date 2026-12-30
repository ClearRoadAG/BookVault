# Executed tests at cf0c19b

Windows, local .NET 10 SDK 10.0.405, existing restored packages, disposable databases. From Source use the repository SDK for each configuration with dotnet build --no-restore -c CONFIG -p:BaseOutputPath=bin/M5/ then dotnet test --no-build -c CONFIG -p:BaseOutputPath=bin/M5/ --logger "console;verbosity=detailed".

|Configuration|Build|Domain|Application|Desktop and integration|Total passed|
|---|---|---:|---:|---:|---:|
|Debug|0 warnings, 0 errors|2|1|54|57/57|
|Release|0 warnings, 0 errors|2|1|54|57/57|

The initial default Debug output copy failed due to locked DLLs. The isolated outputs succeeded. VSTest reported fallback to a user-private temporary directory for artifacts. Local logs are Source/.local/buildDebug, buildRelease, testDebug and testRelease.

- ReferenceAmountTests.ExactOrRejected covers exact minor units and unrepresentable input.
- ReferenceOracle covers the full offline sequence, replay, missing statement line, close, integrity check and verified backup/restore with session reset, rights and history.
- ReferenceClerkAndSupervisor covers company B denial, excessive precision, stale revision, conflicting receipt ID, overpayment, reason and privilege checks, reversal, invalid lines and post-match denial.
- EqualPaymentsAreDistinctAndImmutable covers account validation and mapping, equal payments with distinct IDs and blocked SQL updates and deletes.
- ReferenceUpgradePreservesMapping exercises M4 migration and pre-upgrade verification.
- WindowRendersEverySelectionAtMinimumSize exercises WPF at scale 1 including Open, Draft, Issue twice and AR 120 at revision 3. Receipt entry and reversal were exercised through the service. Manual pointer, keyboard-only, high DPI and screen reader acceptance remain open.
- Existing coverage includes login lifecycle, company isolation, interrupted writes, schema drift, backup replacement, exact financial storage, import formats, cancellation, duplicate handling and archive restore. No real database or external service was used.
