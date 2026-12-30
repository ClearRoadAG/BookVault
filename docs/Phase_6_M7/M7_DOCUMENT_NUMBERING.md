# Company numbering

Series is an audited configuration event with its own unique number. Select Invoice, Bill, Credit, Payment, Journal, CompleteBank, Customer or Vendor and supply a prefix of 1 to 28 ASCII letters, digits, hyphens or underscores. The last committed configuration for that type governs new requests. Without configuration the prefix is the action name plus a hyphen.

Leave the creation number blank to assign the prefix and the next company revision padded to at least six digits. Probe the company number index until unused, including manual numbers. Prefix changes never edit earlier documents. This deliberately permits gaps and does not provide independent gapless fiscal sequences. Manual transaction numbers retain M6 company-wide uniqueness across types. Approve and Post identify the draft and cannot be applied twice. A reversal does not free a number. A manual existing party number still creates a revision.

Assignment and uniqueness validation share the write transaction with the immutable insert. The revision primary key and expected-head check prevent two successful commits against the same head. Refresh on a conflict and inspect History before retrying. A new auto-numbered request after refresh is a new instruction. There is no transport-level idempotency token.
