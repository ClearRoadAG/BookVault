# Repeated Release measurements

Windows 10.0.26100, six logical processors visible, .NET SDK 10.0.405 and runtime 10.0.16. ImportMetrics ran inside the full test suite with concurrent test workloads. Two runs at each size used distinct synthetic December 1999 CAD payments, unique references, one accumulating temporary on-disk SQLite company and warm filesystem caches. Values are milliseconds except final column.

| Rows | Run | Read | Parse | Normalize | Controls | Preview | Confirm | Replay | Inserts | Lookup | Managed delta bytes |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 10 | 1 | 0.39 | 0.25 | 0.46 | 0.06 | 3.96 | 19.40 | 4.29 | 0.69 | 0.13 | 1333520 |
| 10 | 2 | 0.56 | 0.38 | 0.20 | 0.06 | 8.18 | 49.75 | 4.14 | 0.80 | 0.12 | 63940024 |
| 1000 | 1 | 0.63 | 15.18 | 8.14 | 2.26 | 57.45 | 121.45 | 68.68 | 16.61 | 16.71 | 18975192 |
| 1000 | 2 | 0.59 | 12.86 | 8.59 | 3.25 | 96.89 | 157.92 | 66.58 | 19.74 | 9.89 | 13853024 |
| 10000 | 1 | 0.52 | 132.74 | 92.55 | 24.56 | 500.79 | 1238.04 | 657.34 | 332.42 | 143.89 | 5954280 |
| 10000 | 2 | 0.37 | 125.31 | 73.25 | 17.14 | 422.85 | 933.34 | 418.71 | 269.57 | 101.97 | 4467008 |

Preview includes file inspection and current duplicate checks. Confirm includes revalidation, insertion, row readback, reconciliation and commit. Inserts time the progress interval from 0 through 100 inside Confirm. Lookup independently queries each exact key and materializes its payload. Replay times a complete second preview against saved data. These columns overlap. Managed memory is GC.GetTotalMemory after the work minus a collected starting point for the shared runner. This is neither peak memory nor allocation volume.

At 10,000 rows the measured parse rate was about 75–80 thousand rows/s and normalization about 108–137 thousand rows/s. These observations cannot predict real workbook or bank performance. No service target is established. The write gate serializes imports. Larger populations, peak working set and prolonged interaction need qualification.
