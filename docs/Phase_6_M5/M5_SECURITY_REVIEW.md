# Security review

BookVault login, company selection, active membership, role grants and session validity are checked inside the transaction. Every action requires company.view and transactions.view. Draft, issue, receive and match also require transactions.create. Open, reverse and close require company.manage. The existing Company Administrator acts as supervisor. This is a broad grant. Review separation of duties before any real use.

Company and run are query parameters. Account IDs are data, never SQL identifiers. The application records actor, UTC time, request and reversal reason. Tests cover a clerk denied in a second existing company, supervisor-only reversal, missing reasons, immutable history and session invalidation on restore. The service works with a directly constructed local store and zero external provider registrations.

The synthetic boundary is logical. Operators must use disposable profiles and avoid sensitive text. There is no automatic detection of real names in inputs. Local file access, backup custody and recovery rights retain M3 restrictions. SQLite triggers cannot protect against privileged file replacement. No new credentials, remote dependencies, system installations or Windows security changes were introduced.
