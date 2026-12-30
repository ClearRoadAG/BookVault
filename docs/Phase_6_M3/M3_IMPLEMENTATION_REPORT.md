# Phase 6 · M3 implementation

Branch phase-6-m3 extends the Source repository. Development/Phase_6_M3 mirrors docs/Phase_6_M3 because the outer folder has no committed history. Prior evidence remains in place.

| Commit | Change |
|---|---|
| 9c53100 | M2 corrective checkpoint |
| 68b3852 | Baseline and final M2 decision |
| c752d46 | Schema and contracts |
| f8753af | Password security |
| a7e228e | Setup, authentication and session |
| 9133d73 | Scoped administration and guarded storage |
| 20c1e17 | WPF integration |
| d06ef43 | Regression and identity tests |
| 85861f6 | Tested hardening and expanded acceptance suite |
| 285ea2d | EOF whitespace cleanup only |

Release baseline and final build passed with .NET SDK 10.0.405. A running process held Debug outputs, so the process was left untouched. The approved BouncyCastle.Cryptography package was restored locally. Runtime authentication has no network dependency. No accounting implementation, business profile launch or live migration was performed.

From Source with the SDK and restored NuGet packages available, run:

```powershell
dotnet build -c Release --no-restore
dotnet test -c Release --no-restore --logger "console;verbosity=detailed"
dotnet test tests/BookVault.Desktop.Tests -c Release --no-build --filter FullyQualifiedName~MeasurementsAndM2
```

Use a Windows interactive test desktop. The WPF test creates temporary profiles. Do not launch the ordinary executable against a business profile for acceptance testing. See the architecture, security and migration reports for trust boundaries and procedures.
