# M8 implementation plan

Baseline 1153177 in Source. The outer workspace has no commits. Development/PHASE_6_ROADMAP.md ends at broad release gates. Design/BOOKVAULT_DEVELOPMENT_ROADMAP.md defines M8 as release candidate qualification. M6 through M7.1 retain financial and platform conditions. Functionality catalog items outside this gate remain deferred.

1. Close the bootstrap gap in M7_1_CLEAN_MACHINE_RECOVERY.md. Provide owner backup evidence and an explicit desktop recovery mode before initialization. Require an independently retained digest and a vacant target under the existing exclusive lease. Preserve the normal owner restore service and all migrations.
2. Build both configurations with the lab SDK. Run all synthetic suites and add recovery, invalid input, existing target and restart checks. Measure verification and restore. Exercise local Release publishing and check package integrity and upgrade readiness without deploying.
3. Review access, audit, logging, navigation, themes, accessibility and load evidence. Mirror reports in Development. Require independent fleet, signing, upgrade, recovery and owner evidence for release acceptance. Never install, sign with unapproved keys or deploy to production.
