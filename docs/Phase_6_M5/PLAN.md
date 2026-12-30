# M5 implementation plan

Development/PHASE_6_ROADMAP.md stops short of M5. Follow Design/BOOKVAULT_DEVELOPMENT_ROADMAP.md M5 and Functionality/BUSINESS_WORKFLOWS.md first scenario under M4 acceptance restrictions. Actual M4 is archive import. Supply missing balanced posting, duplicate and conflict protection, close and reversal only inside isolated synthetic runs. O01–03 and O04/06/08/09 remain production decisions.

Add application contract, local EF migration for company/run events, recovery coverage and WPF view model. Require active membership and transaction access, reserve reversal and close for management. No provider or historical data connection. Verify draft 120, issue replay, apply 70 then 50, statement vs journal, missing and repeated manual lines, restore, clerk denial and reasoned supervisor reversal, precision, isolation, stale edits and closed period. Run both builds and regression suite on disposable stores.
