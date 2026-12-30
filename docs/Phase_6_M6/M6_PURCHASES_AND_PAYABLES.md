# Purchasing
Purchases → Bill uses the same workflow as sales. Enter a unique internal number, an external reference unique per vendor after trimming and case folding, the payable account, vendor, date and due date. Allocate each line to an expense. Asset purchases and inventory are outside this implementation.

|Action|Debit|Credit|
|---|---|---|
|Post approved bill|Expenses plus tax to configured asset or expense|Payable|
|Payment|Payable|Bank|
|Vendor credit|Payable|Original expenses and tax|

Use History to approve, post or inspect. Use Payables for open documents and due dates, VendorBalances for party totals and PartyStatement for activity. Settlement dates cannot precede existing financial activity on the bill. A vendor credit is tied to one bill. There is no unapplied balance or multi-document payment batch.

The synthetic fixture pays 10 against 52.50, applies a 10.50 credit and pays the last 32. The resulting expense is 40 and recoverable tax is 2.
