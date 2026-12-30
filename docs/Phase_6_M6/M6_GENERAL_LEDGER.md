# General ledger
All journal amounts are decimal and signed debit-positive. Only entries with financial legs other than drafts enter the ledger. Posting consumes the frozen preview. Each journal must balance before the transaction commits. Manual journals accept two distinct accounts, a signed debit and a memo. Opening uses an equity offset.

Select GeneralLedger or enter an account number and run AccountTransactions. The opening includes dates strictly before the start. Activity is ordered by date then event revision. Each detail row shows its opening, movement, running balance, transaction number and linked document. Each account ends with a summary row. Do not add summary rows to detail. History includes operational events too. Selecting a linked row displays the original commands, lines, actor, timestamp and settlement chain.

Close advances an inclusive company cutoff. There is no reopening operation. Confirm pending drafts before closing because a draft in a closed period cannot post. Reverse appends equal and opposite legs on an open date. M5 statement matching remains limited to rehearsal runs.
