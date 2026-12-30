# Backup cost and publication
See [controlled timings](M7_1_PERFORMANCE_COMPARISON.md). Code paths are in LocalDatabase.cs, Recovery.cs, Validation.cs and Projections.cs. The M7 source called Inspect on live, copy and again via Verify. Each performs full integrity_check, foreign_key_check, trusted DDL and history validation, installation and company checks. Fingerprint also serialized the entire JSON payload as another JSON string on each side. No evidence of a forced live checkpoint in Snapshot.

```text
installation lease + setup owner
  ↓ Inspect live
SQLite BackupDatabase (includes committed WAL) → unique .db.partial
  ↓ DELETE journal mode, Inspect copy, compare health + business fingerprints
  ↓ replay and compare projections for ordinary Scale backups
  ↓ SHA-256 twice, flush + read manifest, reject sidecars
publish .db.json → rename .partial to .db → return path
```

The [SQLite backup API](https://www.sqlite.org/backup.html) supplies the consistent image. There is no live file copy or checkpoint assumption. Keep application writers under the installation lease. External edits are unsupported. The cutoff is the snapshot, not the time a user later retrieves it. Publication uses two same-directory moves. The final database name is last. On process loss a partial, sidecar or orphan manifest can remain. Ignore these and retain earlier complete pairs. Verification refuses partial names and WAL, SHM or journal sidecars. Physical durability of directory metadata under sudden power loss remains unqualified.

M7.1 inspects both source and final SQLite image, reads back metadata and digest, and avoids a third identical SQLite traversal. During replacement it reuses current health within the same lease. Books.Payload is length-framed verbatim inside the internal business fingerprint. All columns still participate. This ephemeral comparison is distinct from the unchanged SHA-256 external format. BeforeRestore copies intentionally preserve the damaged state even if derived totals are wrong. Such forensic copies still face the projection gate in Verify and Restore.

## Isolating index cost
Run `python -I ../Development/Phase_6_M7_1/IndexProbe.py` from Source. Python SQLite 3.50.4, disposable Books subset, same 100,000 JSON rows before and after the five actual Scale indexes. Three full checks and three fresh SQLite destinations per state. Synthetic padding, no application checks, competing suite and shell load. Both explicit checkpoint probes returned (0,0,0). These checkpoints belong only to the component experiment.

| State | Bytes | Integrity ms | Backup API ms |
|---|---:|---|---|
| PK only | 84,586,496 | 469.91 / 461.52 / 506.85 | 1089.89 / 1090.95 / 1167.72 |
| Five additional indexes | 95,375,360 | 1008.84 / 980.63 / 1050.22 | 1332.24 / 1381.53 / 1181.52 |

Median check time more than doubled while median copy time rose about 22%. EXPLAIN QUERY PLAN changed the number lookup from primary-key company prefix to BookNumber on company and expression. Keep indexed posting. Index volume and repeated validation contribute to the regression. This experiment cannot assign a precise share of application time to each factor.
