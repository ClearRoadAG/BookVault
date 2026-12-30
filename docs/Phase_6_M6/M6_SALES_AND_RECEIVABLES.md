# Sales and receivables
Use Sales above the M5 rehearsal. Create customer and accounts first. Select Invoice, assign a unique transaction number, set issue and due dates, choose a customer and enter the receivable control. Enter one or more rows of description, income account, quantity, price, fixed discount, optional tax codes and inclusion flag. Leave taxes empty for exempt lines.

Save creates an immutable draft without ledger effect. In History inspect the document, choose Approve and use Load selected to copy its number. Save, then repeat with Post. The accounting date is the original issue date. The actor and UTC timestamp record when approval and posting occurred. Use a fresh number for a replacement draft. Posted invoices support Invoice PDF and Print invoice from a selected document row.

|Operation|Debit|Credit|
|---|---|---|
|Post|Receivable|Income and output tax|
|Payment|Bank|Receivable|
|Credit|Income and tax|Receivable|

Payment and Credit require their own number and a document reference. Apply up to the open amount. Credits allocate against the remaining original components in order with rounding bounded by the remaining value. Use Reverse with the specific transaction number and a reason. Unwind settlements before reversing the entire invoice. Closed dates remain locked.
