# Offline validation

IdentityTests.Isolation attached an EventListener to System.Net.Http, System.Net.Sockets and System.Net.NameResolution before setup. Zero RequestStart, ConnectStart or ResolutionStart events occurred through account creation, password checks, sign-in, membership, authorization, disablement and reset. Tests ran inside the restricted environment. The SDK and package restore were separate development activities.

Source inspection found no Intuit, QuickBooks, HttpClient, external license check or cloud sign-in dependency in src. EF and SQLite operate locally. No unrelated outbound application service was identified. Local settings and optional backup paths still depend on the Windows environment. Mapped drives may be remote. Keep storage on local volumes.

The listener covers managed connection attempts and does not constitute system-wide packet capture or a physical network disconnect test.
