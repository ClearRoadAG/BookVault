# Canadian tax foundation
Select Canada at company creation to use CA, CAD, two decimal places and UTC. Existing companies retain their original currency. No province defaults or filing integrations are installed.

Create a Tax record per component with code, effective date, GST / HST / PST class, percentage, output liability and input asset or expense. Use separate accounts for recognizable classifications. The latest rule on or before the document date wins. A new effective date does not change existing drafts or postings. Comma-separated components share one base. Duplicate classes and combined HST with another class are rejected. Blank means exempt.

Quantity times price is rounded to currency scale before fixed discount. Exclusive lines add each rounded component. Inclusive lines divide gross by one plus the combined rate, round each component separately and assign the residual to net. Rounding uses midpoint-to-even. The Taxes view presents component amounts with negative corrections and source references. It is not a return.

The fixture uses illustrative percentages only. Obtain Canadian professional review of place of supply, applicable rates and dates, registration and invoice disclosures, exemptions versus zero rating, non-recoverable tax, input credits, compounded bases, credit allocations and rounding before use. No legal rates or eligibility decisions are asserted.
