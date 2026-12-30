# Windows desktop qualification

## Verified
WPF STA tests loaded the authenticated shell at minimum size, navigated company pages, exercised M5 and M6 pages, switched theme, reopened settings, logged out and closed the test window. The observed Windows display factor was 1.0. The Accounting test selected Customer, ImportBank, MatchBank and Series. It checked labels and keyboard targets including focusable descendants. It applied 1.00, 1.25, 1.50 and 2.00 layout transforms to the fields and checked for nonzero layout. This does not simulate physical DPI changes, text metrics, clipping checks or per-monitor behavior.

The extended Release run completed 60 passes of 55 page changes in 4.5637 minutes. Samples follow forced garbage collection and cover the test process. The initial three-minute harness deadline expired before all 60 passes. The extended-only deadline was increased. The soak used an intermediate M7 build before final province and match-undo changes. The final ordinary suite reran the shell.

| Measurement | First | Highest sampled | Last |
|---|---:|---:|---:|
| Managed bytes | 12,442,912 | 12,588,648 | 12,453,272 |
| Private bytes | 112,848,896 | 135,479,296 | 120,512,512 |
| Working set bytes | 238,673,920 | 275,791,872 | 259,522,560 |
| Handles | 623 | 633 | 623 |

The last sample retained 10,360 additional managed bytes and 7,663,616 additional private bytes. This short trial cannot rule out slower leaks. PdfPagination verifies 49 long input lines wrap to 98 lines over three pages with an EOF marker. Unsupported Unicode is refused. IntegratedBooks checks invoice totals and PDF header. Structured billing now prints from the frozen draft snapshot with legacy fallback.

## Physical acceptance still required
Use a disposable test profile on a separate Windows test station with each requested display factor and mixed-DPI screens. Move a maximized and restored window between screens with entry forms open. Inspect focus, clipping, scrolling, keyboard tab order, shortcuts, high-contrast behavior and both themes. Complete bank, invoice and recovery journeys using keyboard and a screen reader. Compare a long, accented invoice on paper and in a PDF viewer, verify printer margins and cancel behavior. Repeat long-session memory and close/restart checks with a populated book. No primary Windows display or accessibility settings were changed and no physical print was sent.
