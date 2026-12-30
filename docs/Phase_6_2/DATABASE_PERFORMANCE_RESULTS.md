# Release measurements

Single observed run on this Windows host with the existing SDK 10.0.405. DatabaseTests.Measurements uses Stopwatch, one synthetic company, 250 USD thresholds of 1.23 and 200 sequential scoped reads. Other tests could run concurrently. These are elapsed samples, with provider startup and scheduling effects, unsuitable as service targets.

|Operation|Milliseconds|
|---|---:|
|New file, migration and inspection|129.326|
|Single company insert|96.698|
|First scoped read|5.304|
|One transaction with 250 individual insert saves|397.555|
|200 read transactions|673.159|
|Verified manual backup|61.913|
|Restore including safety snapshot and verification|82.436|

Managed bytes before and after 200 reads with forced collections were 5,767,920 and 5,654,712. The shared test process also rendered WPF. Samples after successive blocks of 55 minimum-size navigation changes at DPI scale 1 follow.

|Changes|Managed bytes|Private bytes|
|---:|---:|---:|
|55|5,699,768|77,684,736|
|110|5,930,080|86,925,312|
|165|5,774,624|78,966,784|

No steady rise in this run. A previous short run rose from 82,436,096 to 85,983,232 private bytes. Long-term retention remains unresolved. Repeat in an isolated process over longer sessions with fixed data and working set sampling. Full integrity scans, serial access, EF tracking during large batches and multiple backup passes will cost more with larger files. Benchmark representative sizes before changing durability or batching.
