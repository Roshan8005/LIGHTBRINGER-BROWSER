# DEVELOPMENT_STATUS.md

- **Current Phase:** Phase 1
- **Current Milestone:** M8 (COMPLETED) -> Next: M9 (v1.0.0 Release Candidate)
- **Completed Work:**
  - **M0–M7:** Lean 6-src + 3-test solution, browser shell, tabs/windows + session snapshots, search engines/bookmarks/history/downloads/find/zoom/print, isolated profiles + WebView2 cookie separation, private browsing + per-origin permissions + selective clear browsing data, Light/Dark/System themes + workspaces/tab groups + vertical tabs + 2-pane split-screen + Settings drawer, Control Center + Feature Registry + Append-Only Audit Log + Entitlements.
  - **M8:** Merged `feature/m7-admin` into `develop`, branched `feature/m8-stability`. Implemented crash recovery (`GetUncleanExitRecoveryAsync` + non-blocking Crash Recovery banner + lazy tab restore), `IdleTabSuspensionPolicy` + `PeriodicTimer` suspension loop gated by `perf.idle_tab_suspension` (skipping active, pinned, split-screen, and audio-playing tabs, resuming on focus), `DatabaseBackupService.CreatePreMigrationBackup` (SQLite online backup + `PRAGMA integrity_check` + retention pruning), and graceful shutdown timer/engine disposal. Verified 79 passing tests, kill-process crash recovery, and real startup/RAM baselines.
- **Active Blockers:** None.
- **Next Priority:** Merge `feature/m8-stability` to `develop`, branch `feature/m9-release`, and execute Milestone M9 (v1.0.0 Release Candidate).
