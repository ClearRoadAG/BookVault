# Financial reports
Reports are read-only projections of one authorized company snapshot. Use Run after changing period or number. History and tax details supplement the following views.

|View|Interpretation|
|---|---|
|TrialBalance|Net debit and credit columns per account through end date|
|ProfitAndLoss|Income less expense within inclusive dates|
|BalanceSheet|Cumulative assets, liabilities, equity and nominal earnings through end date|
|GeneralLedger|All account movements and balances|
|AccountTransactions|One account with running balance|
|Receivables / Payables|Open documents at cutoff with due date|
|CustomerBalances / VendorBalances|Party openings, increases, decreases and amounts due|

Party movement columns use positive increases and negative reductions on both sides. Consult GeneralLedger for actual liability debits and credits. Balance sheet earnings include every nominal movement since inception. No automatic retained earnings transfer occurs. Search filters displayed rows. Exports use the complete report in its original order for the selected period and detail number. Search never changes exported totals.

Synthetic control before settlement

- Opening cash and equity 500. Sales net 120 plus 5 tax. Expense 50 plus 2.50 input tax.
- Trial debit 500 + 125 + 2.50 + 50 = 677.50. Trial credit 500 + 120 + 5 + 52.50 = 677.50.
- Income 70. Assets 627.50 equal liabilities 57.50 plus equity 500 and income 70.
- After both credits, net income 96 − 40 = 56. Net cash 500 + 100 − 42 = 558 and both subledgers are zero.
