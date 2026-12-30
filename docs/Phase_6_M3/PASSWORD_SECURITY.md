# Password security

[Bouncy Castle 2.7.0](https://www.nuget.org/packages/BouncyCastle.Cryptography/2.7.0) supplies Argon2id v19. BookVault uses 65,536 KiB, three passes, one lane, a random 16-byte salt and a 32-byte tag. Memory and CPU cost slow guesses. A single lane limits desktop contention. See [OWASP password storage guidance](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html) and local measurements.

The stored format uses dollar-delimited algorithm, version, m/t/p, padded Base64 salt and tag. It is application-specific. Verification accepts only the current and two-pass profiles, bounds lengths before allocation and compares derived tags with FixedTimeEquals. Successful legacy login rehashes with fresh salt. Unknown users exercise a dummy digest. Full request timing can vary with I/O and state.

Minimum 15 Unicode scalar values, four distinct UTF-16 code units and maximum 256 code units. Whitespace-only values fail. Configure Passwords(minimum) via DI from 15 through 128. Change and reset reject the current password. No periodic rotation, breach-list check or older password history. Transient .NET strings cannot be reliably wiped. The encoded input buffer is zeroed and password controls cleared after commands.

There is no reversible secret to store in M3. Future reversible integration credentials should use Windows DPAPI CurrentUser with a separate lifecycle. Profile loss, account replacement or machine migration can make those blobs unreadable. Plan re-entry or authorized reprovisioning. Never put user passwords into DPAPI, logs or preferences.
