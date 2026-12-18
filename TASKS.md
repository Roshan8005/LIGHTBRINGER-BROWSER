# TASKS.md — Phase 1 Execution Board

| ID | Milestone | Priority | Status | Dependencies | Acceptance Gate |
|---|---|---|---|---|---|
| M0 | Repository Init & Blueprint | P0 | COMPLETED | None | `dotnet build` & empty xUnit pass in GitHub Actions |
| M1 | Main Browser Shell | P0 | COMPLETED | M0 | App launches, loads HTTPS sites, handles network errors cleanly |
| M2 | Tabs & Windows | P0 | COMPLETED | M1 | 10+ tabs stable; closing active tab selects neighbor without leak |
| M3 | Essential Browsing | P0 | COMPLETED | M2 | Bookmarks/history/downloads CRUD persisted; cancel & progress work |
| M4 | Profile Isolation | P0 | COMPLETED | M3 | Integration test proves zero cookie/storage overlap across profiles |
| M5 | Privacy & Permissions | P0 | COMPLETED | M4 | Private mode writes 0 SQLite rows; temp folder deleted on close/restart |
| M6 | UI, Themes & Workspaces | P1 | COMPLETED | M5 | Keyboard nav works; DPI 100%/125%/150% clean; Light/Dark/System |
| M7 | Admin Foundations (LCC) | P1 | COMPLETED | M6 | Flags validate & rollback safely; zero hardcoded admin secrets |
| M8 | Stability & Performance | P0 | COMPLETED | M7 | Kill-process crash test restores tabs; startup/RAM baselines logged |
| M9 | v1.0.0 Release Candidate | P0 | COMPLETED | M8 | Clean Win10/11 VM install/upgrade/uninstall; signed draft release |
