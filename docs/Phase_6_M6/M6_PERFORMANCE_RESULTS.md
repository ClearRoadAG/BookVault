# Measured synthetic workload
Measured at ebdcfc5 before the final export and tax-label changes. One Windows host, local .NET 10, isolated bin/M6 output. These are observations, not service guarantees. Debug and Release runs overlapped. Results include scheduling noise and parallel regression tests.

|Elapsed milliseconds unless noted|Debug|Release|
|---|---:|---:|
|Two drafts, approvals, posting, four rejected calls and follow-up reads|122.59|111.35|
|In-memory directories, GL and P&L|185.74|157.99|
|Projection thread allocated bytes|24,493,824|24,493,360|
|15,002-event SQLite replay|214.66|260.97|
|Trial balance and both party summaries after replay|42.93|26.52|
|One additional journal including replay|250.76|252.13|
|Backup|978.97|967.83|
|Verify plus restore|2578.75|2407.17|
|STA shell test, seconds|37|30|
|Final shell sample working set bytes|434,257,920|469,647,360|
|Final shell sample handles|695|695|

ProjectionLoad uses 10,000 customers, 10,000 vendors and 10,000 two-leg journals. Fixture construction precedes timing. BooksPersistenceLoad replicates validated payloads directly in a temporary database to reach 5,000 of each plus two accounts. It appends a journal through the service, restores and verifies total credits of 5,002. It does not time 15,002 individual writes. The race test allows a lease conflict or stale revision and requires exactly one successful write.

The shell fixture exercises minimum-size navigation and a theme change, with three 55-selection passes. The process sample includes other tests. There is no frame-time, long-duration leak or physical high-DPI evidence. Full replay, local lease contention and UI-thread filtering remain scaling risks.

## Final rerun at 59de04b
The two configurations again ran concurrently. The Release run was slower on SQLite despite shorter shell test duration. These single runs cannot establish a stable percentile or a memory plateau.

|Measurement|Debug|Release|
|---|---:|---:|
|Two documents with denial checks, ms|165.75|175.10|
|In-memory projections, ms|192.10|243.88|
|Allocation on projection thread, bytes|24,494,776|24,232,032|
|Replay 15,002 events, ms|184.59|326.22|
|Three reports, ms|38.34|75.27|
|Additional journal, ms|248.10|286.24|
|Backup, ms|990.21|1353.74|
|Verify and restore, ms|2712.05|3416.55|
|STA shell fixture, s|33|31|
|Final navigation process working set, bytes|451,534,848|414,052,352|
|Final handles|695|707|
