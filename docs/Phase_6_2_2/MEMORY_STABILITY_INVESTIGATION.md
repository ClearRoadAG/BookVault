# C4 | track before release

full.log used the extended isolated probe at 26c8986. Each block performed ten initializations, 500 scoped reads and one backup, verification, restore and exclusive reopen. All 30 exclusive opens succeeded. Samples use forced GC and finalizer waits.

|Block|Managed bytes|Private bytes|Working set|Handles|
|---|---:|---:|---:|---:|
|0|2875232|44367872|115417088|327|
|10|2935640|38178816|111251456|328|
|20|3016912|31866880|105197568|328|
|30|3059672|30670848|105086976|326|

Managed growth was 184,440 bytes. Private allocation ended lower. Working set includes shared resident pages. Neither is a count of retained application objects. The final build's separate ten-block run in retest.log ranged from 2,925,616 managed bytes at start to 2,915,776 at end.

comparison.log separated 40 initializations (+1,832 managed bytes), 1,000 reads (+65,040), 40 backups (+97,968), 40 restores (+192,168) and another 1,000 reads (+8,512). Recovery creates unique paths, safety copies and temporary connections. The difference warrants profiling path and provider caches. Warmup and runtime caching remain possible. No retained-object graph establishes a leak.

shell.log sampled 60 blocks of 55 rendered selections. From block 0 to 59 managed bytes moved 5,229,416 to 5,232,016, private bytes 85,188,608 to 95,318,016, working set 186,478,592 to 208,220,160 and handles 594 to 592. Block 29 private bytes were 95,408,128.

Review found scoped contexts, unpooled connections and disposed transactions, streams and staged copies. Run awaits work and releases the gate in finally. Long callbacks serialize other operations. Navigation retains a fixed page collection. Window and application event subscriptions follow shell and process lifetimes. EventLogProvider appends short fixed codes with no persistent stream. Repeated window destruction and process-global event roots need separate lifetime tracing.

No observed resource exhaustion blocks M3 development. Before release profile hours of recovery, compare fixed and unique filenames, inspect GC roots and native allocation traces, repeat monitor transitions and window recreation. Avoid unattended high-frequency snapshots pending investigation.
