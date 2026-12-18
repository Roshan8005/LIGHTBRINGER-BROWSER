# Known Issues — Lightbringer Browser v1.0.0-rc

1. **Code Signing Pending Founder Decision:** Phase 1 RC binaries and installers are unsigned until the Founder selects a code-signing provider (`SignPath Foundation` free OSS vs `Azure Artifact Signing`). Windows SmartScreen may show an "Unknown Publisher" prompt until signed.
2. **OSS License Pending Founder Confirmation:** Final `LICENSE` file (`MIT` vs `Apache-2.0`) awaits Founder approval before public release.
3. **Unpacked Extensions (Phase 1):** WebView2 Evergreen supports unpacked extensions at the engine level, which is deferred to Phase 2 alongside full extension management UI.
4. **Local Admin Auth (Phase 2):** Phase 1 Control Center (`ControlCenterWindow`) provides read-only diagnostics, feature flags with rollback, and append-only audit logs. Full Argon2id + TOTP MFA + RBAC authentication is scheduled for Phase 2 (`ADR-006`).
5. **Automation API & Sync (Phase 2/3):** `127.0.0.1` bearer-token automation API, encrypted profile backup/import, and optional E2EE sync are scheduled for Phase 2/3.
