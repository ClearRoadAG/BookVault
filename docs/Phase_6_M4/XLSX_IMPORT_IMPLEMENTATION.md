# Workbook extraction

ZipArchive reads parts in memory. The workbook relationship table maps sheet names to worksheet entries. Preview a multi-sheet workbook without a selected sheet to obtain choices, then select a sheet and preview again. Rows use explicit Excel row and cell references. Sparse columns, shared strings, inline text, raw numeric text and cached formula results are read. Empty rows after the header are ignored. Cached values may be stale. Verify them against independent reports.

Set Excel1900 explicitly for integral serial dates. Serial 60, fractional serials and the 1904 system lack support. Style-based date inference and formula evaluation are excluded. No Excel installation, external relationship fetch or archive extraction. Binary parts, duplicate entries, excessive expansion, errors and formulas lacking stored results block reading. The synthetic parts fixture is minimal and does not validate all Office packaging variants.
