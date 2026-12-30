# M8 performance results

Windows x64, lab SDK 10.0.405 and .NET 10.0.16. Synthetic data. Stopwatch milliseconds unless stated. Each row is one observation. Full suites overlapped other lab work. The separate Release scale pass began after both suites and extended navigation exited. No cache eviction, processor pinning, representative fleet or agreed latency threshold.

## Small recovery fixture

| Configuration | Owner backup plus VerifyAsync | RecoverFreshAsync |
|---|---:|---:|
| Debug | 139 | 78 |
| Release | 47 | 90 |

Two accounts and a 3.57 journal at revision 3. Recovery timing excludes user interaction, transfer, credential entry and the two subsequent reopens. The recoverable cutoff is the verified snapshot at revision 3. No wall-clock outage or lost-write guarantee is inferred.

## ScaleBaseline

100,000 synthetic journals, 5,000 customers and 5,000 vendors with two accounts. The fixture replicates valid payloads directly, rebuilds projections, appends a journal, verifies backup and restoration and checks 100,002 credit and clean diagnostics. The compatibility append returns a full snapshot.

| Run | Read | Three reports | Rebuild | Append | Backup | Verify + restore | Compatibility append |
|---|---:|---:|---:|---:|---:|---:|---:|
| M7.1 archived separate Release | 1721.55 | 191.35 | 801.32 | 22.94 | 8205.19 | 21105.67 | 1442.76 |
| M8 full Debug | 1257.45 | 82.55 | 739.89 | 22.15 | 8597.39 | 22294.52 | 1112.41 |
| M8 full Release | 1373.42 | 129.95 | 732.10 | 22.64 | 8527.33 | 21997.11 | 1102.86 |
| M8 separate Release | 1527.63 | 163.26 | 693.69 | 13.08 | 7361.76 | 19626.90 | 1083.04 |

The separate M8 observation was 10.3% faster for backup and 7.0% faster for verification plus restore than the archived separate M7.1 observation. The full-suite results exceeded the historical timings for both operations. No consistent regression is established. Repeat on target hardware before setting service objectives. Large histories still hold the lease for seconds.

The prior row comes from Development/Phase_6_M7_1/M7_1_PERFORMANCE_COMPARISON.md. The smaller 15,002-event Release fixture measured read 134.48, reports 43.34, snapshot save 240.46, backup 1094.41 and verification plus restore 2858.52 ms. Avoid comparing this smaller fixture to the above scale rows.

## Extended desktop run

60 passes of 55 selections with forced collection between samples, Release host 4.3299 minutes, observed DPI scale 1.0. This run overlapped part of Debug testing.

| Measurement | First | Last | Minimum | Maximum |
|---|---:|---:|---:|---:|
| Managed bytes | 12,561,392 | 12,866,160 | 12,561,392 | 12,925,624 |
| Private bytes | 134,086,656 | 124,243,968 | 114,077,696 | 148,287,488 |
| Working set bytes | 259,518,464 | 267,038,720 | 249,798,656 | 291,905,536 |
| Handles | 632 | 629 | 622 | 637 |

Managed memory ended 304,768 bytes above the first sample. No sustained handle growth appeared over this interval. A bounded run with forced collections cannot rule out a long-term leak.
