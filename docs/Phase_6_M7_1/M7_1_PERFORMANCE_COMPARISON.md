# Performance comparison
## Sequential Release measurements
Milliseconds from Stopwatch on this Windows host. Each scale test ran in a separate process after the suites and desktop stress ended. One sample per revision, without cache eviction or CPU pinning. M6, M7, then M7.1. Measurements include the asserted operations and can vary with scheduling and filesystem state.

| Source | Full read | Three reports | Rebuild | Append | Backup | Verify + restore | Later snapshot write |
|---|---:|---:|---:|---:|---:|---:|---:|
| M6 2641764 | 1574.86 | 331.35 | — | 1069.63 | 6179.16 | 16072.77 | — |
| M7 4cf1271 | 1501.87 | 317.43 | 1124.21 | 13.81 | 9312.07 | 26345.94 | 1015.02 |
| M7.1 592786f | 1721.55 | 191.35 | 801.32 | 22.94 | 8205.19 | 21105.67 | 1442.76 |

Relative reduction from M7 was 11.9% for backup, 19.9% for verify plus restore, 39.7% for the three reports and 28.7% for rebuild. These are observations, not service commitments. Full snapshot latency remains material. M6 append returns a snapshot. M7 and M7.1 append returns one entry. The later compatibility write on a further two-unit journal shows the remaining cost of the full result.

## Additional measurements under overlapping load
Same columns, in ms. Use these to assess variability. The two first baselines overlapped. Full-suite trials included other concurrent work.

| Source | Full read | Three reports | Rebuild | Append | Backup | Verify + restore | Later snapshot write |
|---|---:|---:|---:|---:|---:|---:|---:|
| M6 first | 1525.16 | 429.16 | — | 1254.48 | 6512.37 | 18229.33 | — |
| M7 first | 1904.98 | 445.82 | 1475.60 | 14.89 | 10858.50 | 31869.89 | 1742.73 |
| M7.1 full Release | 168.02 | 43.00 | 939.55 | 315.54 | 1185.82 | 3078.09 | 1908.46 |
| M7.1 full Debug | 212.21 | 23.66 | 839.17 | 327.61 | 1093.28 | 2959.97 | 1120.05 |

An intermediate isolated M7.1 prototype measured 6,521.95 and 19,190.87 ms. The final path additionally checks projections on ordinary backup and independent verification and rechecks backup bytes. Only the final sequential row above is used for the headline. The smaller 15,002-event Release test with M6-compatible snapshot save measured 168.02 read, 43.00 reports, 315.54 save, 1,185.82 backup and 3,078.09 verify plus restore.

## Reproduce the equivalent workloads
1. In separate temporary directories use git archive of 2641764 and 4cf1271 from Source. Restore with the existing local NuGet package cache and SDK described in [test evidence](M7_1_AUTOMATED_TEST_RESULTS.md). No checkout or history change is needed.
2. In the disposable M6 BooksVolumeTests.cs only, raise i<5000 to i<100000 and replace b.Events.Skip(2) with b.Events.Skip(2).Take(i<5000?3:1). Update expected revision 15002 to 110002, debit 5000 to 100000 and restored credit 5002 to 100002. No product code edits.
3. Build Release. In each directory run dotnet test tests/BookVault.Desktop.Tests --no-build --no-restore -c Release --logger 'console;verbosity=detailed' --filter FullyQualifiedName~BooksPersistenceLoad for M6, changing the filter to FullyQualifiedName~ScaleBaseline for M7 and M7.1. Use the matching BaseOutputPath if a custom build path was used. Fixture output labels retain their historical names.
4. All seed two accounts, 5,000 customers, 5,000 vendors and 100,000 one-unit journals dated 2026-01-01. One transaction replicates validated templates, outside timing. The schema and serialized sizes differ. Time Book, trial and both party totals, then explicitly repair the synthetic projection gap in M7 builds. Save Next and back up 110,003 events. Time VerifyAsync followed by RestoreAsync to the same installation including pre-restore copy. Login, restored credit 100,002, diagnosis and the independent M7.1 raw-leg oracle are outside restore timing.

See [component analysis](M7_1_BACKUP_PERFORMANCE.md) for the effect of indexing and full checks.
