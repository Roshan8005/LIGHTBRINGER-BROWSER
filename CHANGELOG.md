# Changelog

## [1.0.0] — 2026-12-19 (Phase 1 Release Candidate)

### Highlights (Milestones M0–M9)
- **M0 — Architecture & Foundation:** Lean 6-project `src/` + 3-project `tests/` .NET 10 LTS (`net10.0-windows`) solution with `IBrowserEngine` isolation and EF Core SQLite (`WAL` mode + `PRAGMA foreign_keys = ON`).
- **M1 — Main Browser Shell:** `WebView2BrowserEngine` host, startup Evergreen WebView2 Runtime checker, smart address/search bar, Back/Forward/Reload-Stop/Home, loading progress bar, status bar, and XSS-safe HTML error pages.
- **M2 — Tabs & Windows:** Multi-tab strip, pin/unpin, mute/unmute, duplicate, drag-to-reorder, LIFO reopen closed tab stack, deterministic `DisposeAsync()` on close, multi-window support, keyboard shortcuts, and debounced session snapshots.
- **M3 — Essential Browsing:** Configurable search engines (DuckDuckGo, Google, Bing, Brave, custom `{searchTerms}`), SQLite bookmarks & folders with Netscape HTML import/export, history tracking/search/range-delete, download manager with dangerous-extension confirmation & `Zone.Identifier` preservation, Find in page (`Ctrl+F`), Zoom (`25%–500%`), and Print (`Ctrl+P`).
- **M4 — Profile Isolation:** Multi-profile CRUD, isolated `%LOCALAPPDATA%\Lightbringer\profiles\{id}\webview2\` `UserDataFolder` per profile, profile switcher UI, Manage Profiles dialog, and verified zero cookie/storage overlap.
- **M5 — Privacy & Permissions:** Private Browsing windows (`Ctrl+Shift+N`) with ephemeral temp folders and zero SQLite writes, per-origin site permission prompts & drawer, and selective Clear Browsing Data (`Ctrl+Shift+Delete`).
- **M6 — UI, Themes & Workspaces:** Live Light/Dark/System themes, Workspaces & Tab Groups, Horizontal/Vertical tab strip toggle, 2-pane Split-Screen with `GridSplitter`, Unified Settings drawer (`Ctrl+,`), and `PerMonitorV2` DPI awareness.
- **M7 — Admin Foundations (LCC):** Typed `LightbringerDefaults` JSON config, `FeatureRegistryService` with mandatory security-flag protection & 1-click rollback, `EntitlementService`, append-only `AuditLogger`, and `ControlCenterWindow`.
- **M8 — Stability & Performance:** Unclean-exit Crash Recovery banner with lazy tab restore, `IdleTabSuspensionPolicy` background suspension, and pre-migration SQLite backup with `PRAGMA integrity_check`.
- **M9 — Release Candidate Packaging:** Velopack (`1.2.161`) startup bootstrap & update check hook, `THIRD_PARTY_NOTICES.md`, `PRIVACY_POLICY.md`, `KNOWN_ISSUES.md`, self-contained `win-x64` publish, Velopack Setup EXE + delta + portable ZIP, and `SHA256SUMS.txt`.
