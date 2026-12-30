# Controlled schema evolution

VaultContext.cs contains hand-authored EF Core migrations with SQLite DDL. Foundation (20261230000100) creates the installation and company tables. Policies (20261230000200) adds limits and the owner trigger. No EnsureCreated path, generated snapshot or runtime scaffolding is used. Keep new migrations immutable, append their IDs to the compatibility checks and test each historical fixture. Review SQL constraints separately from the EF model.

A missing file is built under a unique temporary name, inspected and moved into place. An existing file must have a recognized exact history and pass integrity checks. A pending upgrade requires a verified BeforeMigration snapshot. A populated EF migration lock blocks an upgrade for investigation. Reopen and inspect after migration before allowing business calls.

Upgrade creates Foundation with a company, injects a table collision, checks history remains at v1, removes only the synthetic collision and retries. It exercises Down on an empty policy table in the disposable fixture, upgrades again, restores a v1 backup through staged forward migration and rejects an unknown future ID.

Never run Down on live data. It drops policy rows. On failure stop writers, preserve all original files and recovery pairs, inspect the lock and history offline, and test a forward correction on a separate copy. Use a verified restore when necessary. Never blindly delete a migration lock. An interrupted first creation may leave a temporary file for operator review.
