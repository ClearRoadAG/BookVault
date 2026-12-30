# Local performance

Isolated Release run of MeasurementsAndM2, milliseconds. Each iteration starts with a synthetic M2 database, one exact-value record, then provisions a second company. Member and role lists are small. First sample includes cold initialization.

| Operation | 1 | 2 | 3 |
|---|---:|---:|---:|
| Migration with snapshot | 482.54 | 76.97 | 76.39 |
| Hash | 643.15 | 320.60 | 342.48 |
| Verify | 322.35 | 333.24 | 338.16 |
| Sign-in | 355.42 | 305.07 | 363.99 |
| Company switch | 14.53 | 16.00 | 13.72 |
| Authorization | 3.59 | 2.16 | 2.01 |
| Members | 3.80 | 2.00 | 1.89 |
| Roles with permissions | 5.19 | 2.15 | 1.95 |

Managed bytes before and after 200 permission checks with forced collection were 3,846,248 → 3,842,776, 3,854,168 → 3,851,368 and 3,860,312 → 3,857,512. An earlier parallel batch rose by about 71 MB during concurrent hash tests. Isolation did not reproduce that growth. No long-duration leak conclusion follows. The final mixed WPF run reported 671, 673 and 671 handles over three batches of 55 page selections.

Avoid caching grants. The service reads a stamp and joined grants inside a validated transaction. Opening SQLite and checking the schema add fixed cost. Hashing holds the host gate and can delay concurrent work. Benchmark large lists, long soaks and lower-memory devices before distribution.
