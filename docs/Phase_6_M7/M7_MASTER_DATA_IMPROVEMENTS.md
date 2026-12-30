# Directory and contact records

The additive command payload preserves Contacts, Billing, ShippingOrPayment, Registration, Terms and Limit. Address adds street, city, region, postal and country to each of BillTo and ShipTo. All five fields are required once populated. The invoice uses the frozen structured billing address, falling back to legacy billing. No parsing or destructive conversion of old strings.

The People edit box accepts one line per person, for example `Receiving|receiving@example.invalid|5550100|Email`. Preference is Email, Phone or None. A preferred channel requires a value. Delimiters cannot occur inside values. Terms in days still prefill the due date. Names remain editable by appending a new version against the same number.

Customers and Vendors include address, contact and registration details in searchable descriptions. PossibleDuplicates groups current normalized names ignoring surrounding spaces and case, including cross-role matches. These are review candidates, never auto-merged. A second nonblank registration within a directory is refused after trim and case comparison. Confirm shared registration policies before deployment. Search is still a local grid filter. Directory snapshots and exports expose personal details to authorized readers.
