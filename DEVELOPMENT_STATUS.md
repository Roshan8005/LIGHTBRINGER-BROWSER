# DEVELOPMENT_STATUS.md

- **Current Phase:** Phase 1
- **Current Milestone:** M5 (COMPLETED) -> Next: M6 (UI, Themes & Workspaces)
- **Completed Work:**
  - **M0–M4:** Lean 6-src + 3-test solution, browser shell, tabs/windows + session snapshots, search engines/bookmarks/history/downloads/find/zoom/print, isolated profiles + real WebView2 cookie separation test.
  - **M5:** Merged `feature/m4-profiles` into `develop`, branched `feature/m5-privacy`. Implemented Private Browsing windows (`Ctrl+Shift+N`) with ephemeral `%LOCALAPPDATA%\Lightbringer\TempPrivate\{guid}\` `UserDataFolder`, distinct private header/badge + ISP/network-visibility notice, zero SQLite writes (`history_entries`, `sessions`, `session_tabs`, `downloads`, `permissions`), deterministic engine disposal + temp folder deletion on close, `IPermissionService`/`PermissionService` with `OriginHelper.NormalizeOrigin`, permission prompt + Permissions drawer, and selective `ClearBrowsingDataService` (`Ctrl+Shift+Delete`). Verified 63 passing tests and clean WPF launch.
- **Active Blockers:** None.
- **Next Priority:** Merge `feature/m5-privacy` to `develop`, branch `feature/m6-ui`, and execute Milestone M6 (UI, Themes & Workspaces).
