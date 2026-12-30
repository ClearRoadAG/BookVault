# Bank statements

See the [FDX OFX Banking specification](https://financialdataexchange.org/wp-content/uploads/2025/12/OFX-Banking-Specification-v2.3.pdf). Statements exercises simple SGML with OFXHEADER 100 and VERSION 102 and the corresponding XML element tree. The SGML pass closes uncomplicated scalar tags before bounded XML parsing. This does not implement a general SGML grammar or certify all XML 2.x dialects.

Supply one STMTRS with BANKACCTFROM, CURDEF and BANKTRANLIST. Posted date uses the local calendar prefix of DTPOSTED. The full timestamp stays in source fields. LEDGERBAL values are retained. Closing without an opening is not verifiable. FITID is mandatory. Nested transaction structures, investment statements, corrections and pending entries require separate handling. Credit-card paths exist but are unqualified. Review original fields. Ancillary envelope data such as sign-on messages is excluded.
