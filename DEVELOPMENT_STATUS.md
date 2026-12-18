# DEVELOPMENT_STATUS.md

- **Current Phase:** Phase 1
- **Current Milestone:** M4 (COMPLETED) -> Next: M5 (Privacy & Permissions)
- **Completed Work:**
  - **M0–M3:** Lean 6-src + 3-test solution, main browser shell, tabs/windows + debounced session snapshots, search engines, bookmarks, history, download manager, find/zoom/print.
  - **M4:** Merged `feature/m3-browsing` into `develop`, branched `feature/m4-profiles`. Implemented `IProfileService`/`ProfileService` (CRUD, unique `profiles\{profile_id}\webview2\` `UserDataFolder`, last-profile deletion guard, explicit confirmation before disk data deletion, missing-folder recovery), profile-scoped `TabViewModel`/`MainWindowViewModel` (`SwitchProfileCommand` disposes old tabs cleanly), Profile Switcher drawer + badge, and `ManageProfilesWindow`. Verified 56 passing tests (including real WebView2 STA cookie/localStorage isolation test) and clean WPF launch.
- **Active Blockers:** None.
- **Next Priority:** Merge `feature/m4-profiles` to `develop`, branch `feature/m5-privacy`, and execute Milestone M5 (Privacy & Permissions).
