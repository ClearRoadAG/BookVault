# Implementation guide

BookVault.Application/Identity.cs defines service ports and detached projections. Persistence.AddVault registers one internal LocalDatabase behind the identity, company and maintenance interfaces. The existing storage gate and file lease serialize work. Authentication.cs owns the session and parameterized transaction helper. Access.cs implements policy, accounts, memberships and role operations. Passwords.cs implements the independent hash adapter.

IdentityMigration.cs follows M2's versioned EF SQL migration convention. Identity rows are projected by parameterized SQLite commands. Company operations retain EF Core. Both paths verify the trusted schema within a transaction. The WPF view model coordinates session and company state. IdentityPanel handles control events and transient PasswordBox reads. MainWindow hosts the sign-in gate, theme and activity timer.

The original repository accepted caller-selected companies without authentication. M3 checks the session inside the repository and uses real signed-in fixtures for M2 regression coverage. Global account mutations require the setup owner to prevent a delegated administrator from resetting a shared account and impersonating it in another company.
