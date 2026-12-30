# M5 performance observations

IdentityTests.ReferenceOracle used Stopwatch on the local Windows test host with SDK 10.0.405 and temporary SQLite storage. The measurement starts after setup and login. It covers nine sequential service calls including authorization, transaction handling, run reads, writes and intervening assertions.

|Configuration|Elapsed for nine calls|
|---|---:|
|Debug|116.28 ms|
|Release|158.24 ms|

The calls were open, draft, issue twice, receive twice, match incomplete, match complete and replay complete. Backup, restore, close and UI startup are excluded. Each value is one sample during a concurrent regression suite. Release took longer in this sample. These numbers do not establish a configuration ranking or a latency guarantee.

The query uses the company/run/revision key. Projection reads the whole run and reconstructs active receipts. Cost increases with run length. Before expanding the exercise, measure repeated cold and warm runs near the event cap, multiple companies, long histories in WPF and contention. No production threshold was specified.
