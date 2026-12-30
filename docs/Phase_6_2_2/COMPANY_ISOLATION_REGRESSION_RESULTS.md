# Company integrity regression | pass

before.log records successful reassignment after substituting an inert FixedOwner. isolated.log and exploratory.log record incompatible schema rejection followed by the original direct UPDATE against that very file. SQLite error 19, Immutable limit identity, left the old owner unchanged.

RawOwnership used direct SQL with foreign keys first enabled then disabled on its isolated test connection. A valid same-company insert succeeded. Parent ID, row replacement, scale, child owner, case variant and cross-owner replacement, mismatched currency insert, deletion with a child, and binding edits failed. A transaction changed units and deleted the child. Reinsert under the other company failed. Explicit rollback restored the original 123 units and owner. Deleting the child then the unused parent succeeded. No cascade is allowed. Changing the definition to CASCADE failed schema validation.

retest.log confirms unknown scope rejection, foreign insert refusal, A/B/A reads and zero foreign EF updates/deletes. Raw orphan insert and precision changes failed. Raw amount changes and deletions are still possible for an unrestricted writer. SQL ABORT rejects a statement. The unit of work rolls back the enclosing transaction on exceptions. final-tests.log covers cancellation, duplicate, explicit rollback, migration and restored ownership.
