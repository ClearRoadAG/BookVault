# M8 implementation report

The Phase 6 overview reflects M0–M1. The M8 row and release controls in Design/BOOKVAULT_DEVELOPMENT_ROADMAP.md govern this review. M7.1 identified the missing pre-initialization entry point in its clean recovery procedure. No additional financial module was specified.

## Synthetic operator walkthrough

1. In an isolated profile, sign in as the setup owner. Open Account and select **Create verified backup of all companies**. Wait for confirmation. Preserve the .db and adjacent .db.json together. Record the selectable SHA-256 separately through an independent trusted channel. The receipt shows UTC metadata. Freeze writes before the final cutoff.
2. On an empty isolated destination with compatible binaries, launch **BookVault.Desktop.exe --recover** directly before any ordinary startup. The existing Debug launcher does not forward arguments. Choose the local .db, paste the 64 hexadecimal characters and confirm. Cancel is the safe default. Keep the app open until a result appears.
3. On success close and reopen normally. Sign in again. Check companies, permissions, trial, open items, taxes, audit and corrected statements against the cutoff. Repeat after restart. If recovery is unconfirmed preserve all copies and inspect the target before any further startup. Never remove a live database to make room.
4. Existing installations cannot be overwritten from this screen. Existing authorized replacement remains available at the service layer. Backup settings still use the profile Backups folder or BOOKVAULT_BACKUPS.

## Release rehearsal

The local framework-dependent Release publish contains 72 files and 46,545,243 bytes. BookVault.Desktop.exe is native x64 on x64 Windows with Authenticode status NotSigned. The application requires .NET 10 and Windows Desktop 10. The lab inventory digest was D98BB03D647485234457C723840B580555BC0C803F39D07CDB51F7FF30ACBB8C. This identifies only the inspected unsigned output.

A disposable test built 1153177 and f9e69c6 independently from Git. The first process created a synthetic three-event store and verified a BeforeUpgrade snapshot. The second reopened the same store with M8. The third ran M7.1 against a separate fresh restore of the original snapshot. All three authenticated and agreed on revision, 3.57 debit and zero projection diagnostics. No business writes were permitted between cutoff and rollback in the fixture.

## Outstanding fleet rehearsal

Require an approved isolated image, signed installer, publisher pin, authenticated package digest, approved source and target versions, runtime and patch inventory, protected profile and independent media. Check free space for staging, database copies, journals and rollback on each volume. Record incident lead, maintenance window, recovery objectives and patch schedule before draining clients. Keep writes frozen through migration, access checks and financial comparison. If any check fails, isolate the failed state, restore the earlier binary and its matching cutoff on a separate path and reconcile before reopening. Verify interrupted servicing, low space, blocked downgrade, retained data on uninstall and independent recovery with actual key custody. No deployment occurred.
