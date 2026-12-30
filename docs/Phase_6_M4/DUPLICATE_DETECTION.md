# Duplicate review

The unique key is company plus a JSON tuple of kind, institution and account for bank entries, and source ID. Other kinds use empty bank dimensions. A matching key with identical original and canonical field serialization is Exact. Changed content or ordering can yield Conflict. Both stop the batch. Review IDs and compare against prior receipts. Never change IDs merely to bypass a collision.

A nonunique signature uses kind, account, date, currency, canonical amount, reference, party, name, customer, vendor and parent. A different ID with the same signature is Probable. Inspect every candidate and check the separate events confirmation only when all are legitimate. Mixed decisions require a corrected export copy and new preview. No deletions or merges.

No fuzzy matching or guaranteed identification across inconsistent institution IDs, source namespaces, changed descriptions or partial exports. Reconcile overlaps independently. Revalidation and SQLite uniqueness protect a replay, including a retry after uncertain commit.
