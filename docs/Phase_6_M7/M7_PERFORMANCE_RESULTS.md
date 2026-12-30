# Accounting performance measurements

All times below are milliseconds from Stopwatch on the same Windows host. Release uses the local .NET 10 SDK. M6 code was 2641764 with a scaled copy of the existing BooksPersistenceLoad test. M7 is 7b99731. Use ScaleBaseline with the Release acceptance output. To recreate M6 use the M6 fixture, change the upper bound to 100000, take all three templates below 5000 and only the journal thereafter, then expect 110002 events, 100000 trial debit and 100002 restored credit. No historical migration was edited.

Each run creates two accounts and 100,000 two-leg journals of one unit plus 5,000 customers and 5,000 vendors on 2026-01-01. The fixture copies valid templates in a single synthetic transaction. This creates 200,000 ledger legs. Both versions post the same two-unit Next journal at revision 110002 and restore the resulting 110003 events. Random IDs, timestamps, serialized schema additions and indexes differ. No seed timing was captured separately. Reports include trial, customer and vendor balances. M7 rebuilds projections explicitly after direct SQL seeding before measuring the incremental append. Production writes maintain them transactionally.

| Run | Full read | Three reports | Rebuild | Append | Backup | Verify and restore |
|---|---:|---:|---:|---:|---:|---:|
| M6 isolated Release | 1668.53 | 542.70 | n/a | 1450.56 | 6821.13 | 17903.69 |
| M7 isolated Release | 1531.34 | 358.52 | 1316.21 | 19.61 | 10330.24 | 27927.38 |
| M7 Release full suite | 1643.05 | 269.13 | 1874.16 | 31.60 | 10302.41 | 36812.46 |
| M7 Debug full suite | 1537.93 | 265.80 | 1701.81 | 18.31 | 9980.30 | 29182.10 |

## Interpretation
M6 returns an entire snapshot. M7 Append returns the committed entry. This is the same accounting change with a smaller result. The compatibility Book write after restore on one additional journal took 1049.17 ms in the isolated M7 run, 1530.25 ms in the full Release suite and 1226.58 ms in Debug. The desktop still pays for copying the event array and generating the selected report. No interactive latency claim follows from these measurements.

A preliminary M7 query produced a 1637.30 ms append. Specifying the expression indexes and joining the deduplicated revision keys to Books changed the early retest to 15.22 ms. The final measurements above supersede both. Backup and recovery cover more indexes and larger payloads. Full-suite runs overlapped other tests and the navigation trial. Isolated runs are single observations, not distribution estimates. Report, backup and restore times need repeatability and workload testing before service commitments.

The original 15,002-event M6 test measured 286.54 read, 82.56 reports, 288.61 snapshot write, 1111.43 backup and 2778.05 verify/restore. The M7 full Release version of that original fixture measured 177.34, 39.13, 385.37, 1310.87 and 4699.43 respectively. The latter write returns full history and also catches up projections after direct SQL fixture inserts. The original test still prints its historical M6 label.
