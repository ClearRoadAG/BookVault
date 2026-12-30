# M6 implementation plan
Baseline c90c8b7. M5 acceptance B matches the isolated ReferenceEvents replay, three accounts and one invoice per run in ReferenceSales and its oracle tests. The Phase 6 roadmap stops specifying work after M3. Follow the supplied M6 scope. Retain offline WPF, local SQLite and M3–5 trust, recovery, accessibility and deployment gates. Never treat rehearsal events or imported archive rows as live balances.

1. Add an immutable company event table after Reference and extend schema checks, upgrade, fingerprint and restore. Reuse Atomic, Guard and company precision. No historical migration edits.
2. Project numbered account and party revisions and effective tax rules. Freeze document lines and taxes at draft. Require approval before balanced posting. Derive settlements, credits, reversals and a company close watermark from history.
3. Project debit-positive journals into cutoff and period reports. Integrate forms, sortable history, statements, print, PDF and CSV in the authenticated shell.
4. Run synthetic two-sided accounting oracles, denial, contention, upgrade and restore checks plus prior suites in isolated outputs. Measure replay cost and disclose gaps before acceptance.

WPF → application contracts → authorized SQLite transaction → immutable events → reports.
Keep M5 matching isolated. No M7, real files, statutory claims or new infrastructure.
