# IIF records

The [Intuit header and import kit guide](https://quickbooks.intuit.com/learn-support/en-ca/help-article/list-management/iif-overview-import-kit-sample-files-headers/L5CZIpJne_CA_en_CA) describes sample structures. Export capabilities vary. Tabs and ! record headers drive this reader.

| Tag | Identity and handling |
|---|---|
| ACCNT, CUST, VEND, EMP, INVITEM, CLASS | NAME within kind. Account, customer, vendor, employee, item and class history |
| TRNS | TRNSID, TRNSTYPE, DATE, AMOUNT, ACCNT, DOCNUM and MEMO |
| SPL | SPLID and parent TRNSID. At least one signed split |
| ENDTRNS | Terminates current group |

GENERAL JOURNAL, INVOICE, PAYMENT, BILL, CHECK and TRANSFER are exercised. Head plus splits must net to zero in a single currency. Set a verified currency default when absent. Unknown records block import. Missing IDs, orphan splits and truncated groups require correction. NAME is retained without assuming a customer or vendor. Payroll, tax rules, payment applications and native item costing are outside this reader. Extra columns remain in the original row for review.
