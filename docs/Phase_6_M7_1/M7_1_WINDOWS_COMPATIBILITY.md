# Windows desktop evidence
| Area | Observed | Still required |
|---|---|---|
| DPI | WPF reported 1.0. LayoutTransform factors 1, 1.25, 1.5 and 2 yielded positive field widths and heights | Actual 125%, 150% and 200% launch and live changes. Check clipping, scroll, dialogs, docking and mixed monitors |
| Input | Focusable tab target or descendant and automation names checked on customer, import, match, series and correction fields | Complete keyboard-only task with focus order, error recovery and real screen reader narration |
| Invoice output | PdfPagination wraps 49 long lines into 98 text operations and three pages. Checks EOF and rejects unsupported glyph. IntegratedBooks checks invoice values and PDF signature | Visual viewer inspection across paper sizes, glyph coverage, margins and physical print |
| Lifecycle | STA shell startup, navigation, theme change, storage errors and shutdown. SQLite child process interruption tested separately | Force-stop WPF in a disposable session and verify restart at key boundaries |

## Navigation trial
BV_EXTENDED=1 on the Release shell ran 60 passes of 55 selections, 3,300 total. Test-host elapsed 4.5139 minutes. The fixture forces GC and samples after each pass. Some integration tests ran concurrently in other processes.

| Sample | Managed bytes | Private bytes | Working set bytes | Handles |
|---|---:|---:|---:|---:|
| 0 | 12,233,784 | 103,329,792 | 227,000,320 | 639 |
| 59 | 12,525,600 | 120,692,736 | 259,457,024 | 629 |

Managed memory grew by 291,816 bytes between endpoints. Working set grew by 32,456,704 bytes. No claim of a leak-free plateau. Repeat with real device transitions, hours of report/print cycles and an idle baseline. The extended run used the pre-extension field set. A focused rerun adding VoidStatement passed in Release (29.1027 s) and Debug (23.5333 s). No display, accessibility or printer setting changes.
