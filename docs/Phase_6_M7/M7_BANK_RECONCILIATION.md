# Live bank reconciliation

Use the Accounting operation selector. Company management is required in addition to the complete book read permissions. This does not convert the M5 rehearsal.

1. Create or select an active non-control Asset. Register it once using Bank, a unique operation number and a display name. The account master governs deactivation.
2. Use ImportBank. Give the statement an immutable number, end date, account and signed opening and closing. Paste CSV with this exact header. Use stable bank-provided IDs, ISO dates and invariant signed amounts, positive for deposits.
```csv
id,date,amount
DEP7,2026-01-12,108.50
FEE8,2026-01-15,-2.50
```
First statement starts at zero. Include a separate opening line matched to a posted opening journal if needed. Subsequent statements require completed predecessors, non-overlapping dates and exact carry-forward. IDs cannot recur within the account, including case variations. Statement movement must explain closing. No original files are retained. Simple quoting is supported, embedded delimiters, multiline fields and alternative bank formats are not. The command payload limit is 100,000 serialized characters.

3. Run Unmatched through the desired date. The source is the statement number or posting number. Statement line ID appears in Document. MatchBank takes a unique event number, statement and row. Blank posting selects only a unique exact date and signed residual. Enter a posting for manual clearing. Zero amount applies the line remainder. Signed partial amounts cannot exceed either remainder. Split lines and multiple receipts are possible. UndoMatch takes the match number and a reason before completion.
4. Record fees or corrections with a separate authorized Journal and memo, then match. A closed period cannot be backdated. A reversal is another movement. Matches never edit posted legs.
5. CompleteBank requires every row cleared and ledger less outstanding movements equal to closing. A later completion or release is rejected. Reconciliations shows events. Inspect the source for actor, timestamp, signed amounts and references. Outstanding ledger items can carry over.

```mermaid
stateDiagram-v2
[*] --> Imported
Imported --> Partial: MatchBank
Partial --> Partial: Allocate or undo
Partial --> Cleared: Last residual applied
Cleared --> Partial: UndoMatch
Cleared --> Completed: Verify adjusted ledger
Completed --> [*]
```

No reopening completed statements or cancellation of an erroneous import. Confirm input before import. Credentials, external bank connections and automatic feeds are outside this workflow.
