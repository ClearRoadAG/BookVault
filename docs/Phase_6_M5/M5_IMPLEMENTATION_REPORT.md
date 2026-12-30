# M5 implementation

The short Development roadmap lists M2 and M3 as pending and provides no M5 definition. The design roadmap selects the offline reference slice conditionally. This implementation follows its M5 synthetic oracle and the first Functionality/BUSINESS_WORKFLOWS.md scenario. The delivered M4 at 457e06c is historical import, so the required posting controls are implemented locally for this exercise. M4 acceptance conditions still apply.

## Walkthrough in a disposable company

1. In Sales, management chooses a unique run ID, sets three account IDs and opens one period. Give a Standard User access to this company only. That user reads the same run.
2. Enter a synthetic customer ID and 120. Draft then Issue twice. Expect one SIM number, debit receivables and credit revenue for 120.
3. Receive R1 for 70. Compare statement due and AR at 50. Receive R2 for 50. Expect bank and revenue 120 and AR zero.
4. Enter statement ID S1, closing amount 120 and R1=70 to see an exception. Under S2 enter R1=70,R2=50 and Match twice. Expect two matches and zero difference. Management may close. A read returns the latest revision and history.
5. In another run repeat through step 3. Before matching, try Reverse with R2 and a reason as clerk, then as management. The clerk control is disabled and the service denies direct attempts. Management restores AR to 50 and reduces bank to 70.

No real files, external registration, money movement or import-to-ledger conversion are involved. Run IDs and receipt IDs are case sensitive. Use dot decimal input.
