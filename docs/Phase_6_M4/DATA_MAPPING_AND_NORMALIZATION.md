# Profile guide

Open Data Import with imports.manage. Choose a local file. Set sheet when prompted, header row, date format, decimal separator and encoding. Type and Currency are explicit defaults for blank fields. Use one source-to-target pair per line, for example

```text
Transaction ID=Id
Posted=Date
Gross=Amount
Client=Customer
Document=Reference
```

Matching names bind case-insensitively. Explicit source names must match exactly after header trimming. Targets include Type, Id, Parent, Name, Party, Account, Institution, Class, Customer, Vendor, Item, TaxCode, AccountType, Description, Reference, Currency, Date, Amount, Debit, Credit, Rate, Tax, TaxTotal, Opening, Closing, Total and Outstanding. Supply a stable source identifier. Choose a kind from the Type list. Company and Employee rows describe history only.

Preview shows Original and normalized projections. Correct missing or colliding mappings and repeat. Give the profile a company-local name and save. Saving the same name replaces the mapping. IIF and statement readers use native fields. No arbitrary expressions or code. Date options include M/d/yyyy, d/M/yyyy and ISO. Currency codes are uppercased. Source values remain separately available.
