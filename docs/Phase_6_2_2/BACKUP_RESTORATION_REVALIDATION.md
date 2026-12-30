# Backup and restart | pass

e0de1a9 validates the staged database and compares business fingerprints after installation. Recovery uses SQLite BackupDatabase for online snapshots, standalone journal mode, SHA-256 and health metadata, a pinned verified source, installation and owner checks and a safety snapshot for existing targets. A checksum alone does not authenticate a backup. Recomputed checksums on divergent files still failed validation.

Final retest.log used a 57,532,416-byte main file, seven companies and 150,029 limits. A reader held a cursor. A separate transaction changed 901 to 902 units without committing. WAL measured 8,272 bytes. The separate destination retained 9.01, integrity_check ok and the same ordered owner, ID, currency, scale and units digest as the source after rollback.

    3B54E3649899D5C773CEE2DD3315B5D93E1F56F804F01C0B5FAC8414C988ED85

The backup child was killed at 81,920 bytes without completed metadata. Verification rejected the partial file. Source health passed. Byte corruption failed verification and installation and left the destination digest unchanged. Small-file restoration is covered in isolated.log and final-tests.log.

The write child was killed after 25 saves inside an uncommitted callback. Exit −1. Both the initial full variant (zero remaining WAL bytes) and pinned-reader isolated variant (16,512 WAL bytes) recovered the committed company, zero pending limits and healthy storage. These are actual process kills. Power loss, continuous writes, disk exhaustion and interrupted installation remain untested.
