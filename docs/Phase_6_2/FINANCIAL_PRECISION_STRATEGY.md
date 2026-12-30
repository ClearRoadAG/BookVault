# Exact amounts

[EF SQLite limitations](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations) informed the decision. Decimal text can round-trip but ordinary text order is lexical. REAL introduces binary rounding. M2 persists signed 64-bit INTEGER minor units in a STRICT table. Domain and application amounts are decimal. No implicit FX or scale conversion is allowed.

Money.Encode checks representability at the requested scale, multiplies by ten for each place and checks conversion to Int64. Decode divides in decimal. At scale 2 the positive maximum is 92,233,720,368,547,758.07. Scale 8 supports 0.00000001. Reject values outside range and extra nonzero places. Money.Round is an explicit opt-in midpoint-to-even operation, so 1.005 becomes 1.00 and 1.015 becomes 1.02 at scale 2. No posting or jurisdiction-specific rounding policy is approved.

Codes use uppercase ISO-style identifiers with an explicit fixed scale per company. The format check does not validate registry membership or mandated exponents. Require an approved currency catalog before business use. The eight-place USD fixture is a synthetic boundary test.

Compare, sort and sum only within one owner, currency and precision. Integer SUM can overflow. Surface that failure or accumulate with checked decimal under a documented range. Avoid TOTAL, AVG and REAL casts. Exact tests cover scale 0, 2, 3 and 8, repeated addition, negative, maximum, overflow and midpoint values. IntegerOrderAndSum verifies numeric ordering and an exact 1102-unit sum.
