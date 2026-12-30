# Six warmed Release runs

Final retest.log used Windows 10.0.26100, six logical CPUs, SDK 10.0.405, .NET and EF SQLite 10.0.16, SQLite 3.54.0. Each run used a fresh local temporary file, one company, 250 USD 1.23 rows, 200 sequential reads, verified backup and restore including safety copy. Main files measured 163,840–167,936 bytes versus 106,496–110,592 previously. Binding history and additional indexes consume space.

|Operation (ms)|Minimum|Median|Maximum|6.2.1 median|
|---|---:|---:|---:|---:|
|Initialize|74.03|81.605|90.90|73.19|
|Create|16.95|18.61|27.95|14.19|
|First read|2.28|2.80|5.10|2.315|
|250 saves|86.53|343.68|653.10|257.50|
|200 reads|522.39|583.775|634.86|442.26|
|Backup|33.20|34.395|39.97|28.89|
|Restore|77.17|88.345|115.04|75.75|

All medians increased. Sequential reads rose about 32%. Checks on each connection and under write transactions add work. Save timing varied widely. These stopwatch measurements include scheduling and uncontrolled disk caching. No causal attribution or service target follows. The earlier single M2 observation in Phase_6_2/DATABASE_PERFORMANCE_RESULTS.md is less comparable than the repeated Phase 6.2.1 baseline.

The five-million-term SQL sum took 1059.83 ms and queued health took another 798.13 ms. Limit callback duration in M3. Profile before considering changes to validation.
