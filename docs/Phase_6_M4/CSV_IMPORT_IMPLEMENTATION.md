# Delimited input

Use utf-8 with or without BOM. Choose 1252 only when the source encoding is known. Strict UTF-8 decoding rejects invalid bytes. Tables estimates comma, semicolon, pipe or tab from the selected header. TextFieldParser handles quoted delimiters and doubled quotes without trimming the original field. Empty lines are skipped. Use a unique, nonblank header and uniform row widths.

Example with Header 1, decimal comma and dd/MM/yyyy

```text
Id;Type;Date;Amount;Currency;Name
A1;Payment;31/12/1999;12,0040;EUR;"Shop; North"
```

Inspect the mapping before confirmation. Header punctuation can mislead delimiter detection. For irregular exports prepare a separate clean copy and preserve the original hash. Thousands separators are rejected. No script, spreadsheet expression or command is evaluated.
