# Architecture changes

The existing Sales destination hosts SalesPanel. SalesViewModel translates form input to typed requests and carries the last observed revision. The shell refreshes the panel on navigation and access changes. The application contract IReferenceSales returns one snapshot including history. LocalDatabase implements it using the existing asynchronous gate, background worker, session guard and SQLite transaction. The domain parser bounds decimal input before conversion.

Each run represents one synthetic period and service invoice. Each posting contains a single amount shared by a debit and a credit. Receipt reversals append compensating entries. Statement due uses issued draft amount less active allocations. Ledger AR uses debit and credit totals. Both must agree before commit and bank plus AR must equal revenue. Manual matching compares exact receipt identities and amounts with the latest statement, checks its sum and closing balance, and generates no journal.

A replay of an identical action and key returns the current snapshot. Changed details on that key are rejected. New commands require the current revision. The run identifies the issue request and invoice number. Receipts, statements and reversal targets have their own references. No provider ports are needed. The historical archive remains independent.
