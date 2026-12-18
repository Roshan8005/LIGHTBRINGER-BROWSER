# AI_HANDOFF.md

- **Last Updated:** 2026-12-19
- **Handed Off To:** Antigravity (Lead Autonomous Engineering Agent)
- **Active Branch:** `feature/m4-profiles` (M4 completed and verified)
- **Next Action:** Merge `feature/m4-profiles` into `develop` (no fast-forward), branch `feature/m5-privacy` from `develop`, and implement Milestone M5 (Privacy & Permissions: Private browsing windows with isolated `%LOCALAPPDATA%\Lightbringer\TempPrivate\{guid}\`, zero SQLite history/session/download writes, temp folder deletion on close/startup, per-origin `PermissionRequested` prompt + SQLite `permissions` table, and site-data clearing).
- **Open Founder Decisions Before v1.0 Launch:** Pick OSS license (`MIT` or `Apache-2.0`) and code-signing provider (`SignPath Foundation` free OSS vs `Azure Artifact Signing` $9.99/mo).
