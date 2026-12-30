# M5 technical acceptance

**B. Accepted with conditions** for isolated synthetic development only. Review before authorizing another milestone. M6 has not started.

## Decision basis

The design roadmap's offline sales walkthrough is implemented at cf0c19b. Development/PHASE_6_ROADMAP.md has no specific M5 row. The accepted M4 archive differs from the design roadmap's assumed ledger kernel. The missing posting behavior is confined to a synthetic company-scoped run. No general ledger or production migration is approved.

The fixture verified no effect from a draft of 120, one issue on retry, 50 outstanding after receiving 70, then bank and revenue of 120 with zero receivables. Missing lines raised an exception. Replaying a complete statement preserved two matches without extra cash. Restoring the isolated database reproduced balances, matches, history and management access after login. In a separate run the clerk was denied reversal. Management reversed 50 with a reason, leaving bank 70 and AR 50.

Debug and Release built without warnings or errors. All 57 tests passed in each configuration. See [test evidence](M5_AUTOMATED_TEST_RESULTS.md), [timings](M5_PERFORMANCE_RESULTS.md), [walkthrough](M5_IMPLEMENTATION_REPORT.md), [architecture](M5_ARCHITECTURE_CHANGES.md), [migration](M5_DATABASE_CHANGES.md), [security](M5_SECURITY_REVIEW.md) and [limits](M5_KNOWN_LIMITATIONS.md).

## Checkpoints in Source

- 3e71ab6 recorded scope and acceptance criteria before code.
- 17247c9 added the service, migration and recovery integration.
- 4a9455d added the WPF workflow and both reference scenarios.
- cf0c19b added configurable account IDs, input precision protection and additional coverage.

## Conditions and next decision

Use disposable company databases only. The UI label does not isolate the normal Windows profile. Preserve backups and do not start an upgraded executable against any business database. The normal Debug location was locked by a running process. Both builds used bin/M5 and the standard launcher was left unchanged.

No unresolved failure was observed in the tested reference workflow. The first match freezes payments even when incomplete. Resolve statement errors with a new ID. Broader posting, formal role separation, recovery on a second host, load qualification and manual accessibility review remain open. Retain all M3 and M4 restrictions. Review O01–03 and O04/06/08/09 before expanding this workflow.

Recommend an owner review of this slice followed by selection of one M6 optional branch with its own prerequisites, success, denial, exception and restoration fixtures. No branch has been authorized by this report.
