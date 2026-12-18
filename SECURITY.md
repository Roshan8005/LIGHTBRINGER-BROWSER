# SECURITY.md

## Mandatory Phase 1 Controls
1. `AreHostObjectsAllowed = false` for all internet origins.
2. Dedicated WebView2 `UserDataFolder` per profile; verify isolation via integration tests.
3. Private mode uses isolated temp folders and skips all SQLite history/session/download writes.
4. Validate external URI schemes before `Process.Start` (block silent `file://` and `javascript:`).
5. Never disable TLS certificate validation in production builds.
6. Confirm potentially dangerous downloads (`.exe`, `.msi`, `.ps1`, `.bat`, `.scr`) and preserve `Zone.Identifier`.
7. Bind any Phase 2 automation API strictly to `127.0.0.1` with random per-session bearer token + UI kill switch.
8. Authenticode sign all release executables/installers with RFC 3161 timestamp; verify HTTPS manifest + SHA-256 before applying updates.

## Reporting Vulnerabilities
Do not open public issues for security vulnerabilities. Report privately to `[founder-security-email]`.
