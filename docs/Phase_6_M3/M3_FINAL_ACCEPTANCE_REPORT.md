# B. ACCEPTED WITH CONDITIONS — M4 may begin with restrictions

The tested implementation at 85861f6 passed 39 Release tests, including WPF, M2 migration, restore, company isolation and offline identity. 285ea2d changed trailing whitespace only. See M3_IMPLEMENTATION_REPORT.md for checkpoints and EXECUTION_EVIDENCE.md for results. This decision is technical and excludes production release approval.

## Conditions

1. Continue development with synthetic data and a trusted Windows profile. Restrict access to the database and backups. Establish custody of the first owner before opening an upgraded installation. Local file administrators remain outside the RBAC boundary.
2. Keep global account management with the installation owner. Review sole-owner recovery, emergency access, reset delivery and restoration of historical credentials before deployment. Do not create a fallback administrator.
3. Treat permission definitions as provisional. Every new business service must validate current membership, explicit grants and record ownership in its transaction. No data may be loaded solely from a navigation selection.
4. Review company setup defaults before real use. The WPF form provisions US/USD/UTC with a January fiscal start. Validate full keyboard and accessibility behavior, high DPI, longer workloads, package advisories and backup recovery under operator supervision before release.

The M2 financial protections remain in place. No M4 work was performed.
