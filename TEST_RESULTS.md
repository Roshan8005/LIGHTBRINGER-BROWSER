# TEST_RESULTS.md — Real Verification Evidence

## Milestone M8 (`feature/m8-stability`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`)
- **Release Build (`dotnet build Lightbringer.sln -c Release`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (23.53s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **46 passed**, 0 failed (3.53s) — includes `M8StabilityTests.IdleTabSuspensionPolicy_SkipsActivePinnedSplitAudioAndRecentTabs`.
  - `Lightbringer.Integration`: **24 passed**, 0 failed (10.65s) — includes `M8StabilityIntegrationTests`:
    - `DatabaseBackupService_CreatesIntegrityVerifiedBackupAndPrunesOld`
    - `SessionSnapshotService_DetectsUncleanExitAndClearsOnMarkClean`
  - `Lightbringer.UITests`: **9 passed**, 0 failed (4.39s) — includes `CrashRecovery_ShowsBannerAndRestoresTabsLazily`.
  - **Total:** **79 passed**, 0 failed.
- **Real Kill-Process Crash & Performance Baselines (`Lightbringer.Desktop.exe`):**
  - **Cold Startup (`MainWindowHandle` ready):** `3511 ms`
  - **Idle Working Set RAM (post-startup):** `168.1 MB`
  - **Kill-Process Crash (`Stop-Process -Force`) -> Warm Relaunch:** `2736 ms`, `149.8 MB` Working Set, `MainWindowTitle='Lightbringer Browser'`, `GracefulExited=True`.

## Milestone M7 (`feature/m7-admin`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`)
- **Release Build (`dotnet build Lightbringer.sln -c Release`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (20.97s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **45 passed**, 0 failed (5.34s) — includes `M7AdminUnitTests` (`LightbringerDefaults` validation, `IAuditLogger` append-only contract check).
  - `Lightbringer.Integration`: **22 passed**, 0 failed (13.50s) — includes `M7AdminServicesTests`:
    - `FeatureRegistry_BlocksDisablingMandatorySecurityFlags` (4 security flags)
    - `FeatureRegistry_ToggleAndRollback_RestoresPreviousStateAndLogsAudit`
    - `EntitlementService_NeverGatesCoreOrPrivacy_AndChecksPaidTierFlags`
  - `Lightbringer.UITests`: **8 passed**, 0 failed (6.80s).
  - **Total:** **75 passed**, 0 failed.
- **WPF Launch Verification (`Lightbringer.Desktop.exe`):**
  - **Result:** `Launched=True`, exited cleanly without crash.

## Milestone M6 (`feature/m6-ui`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`)
- **Release Build (`dotnet build Lightbringer.sln -c Release`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (17.79s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **43 passed**, 0 failed (2.75s).
  - `Lightbringer.Integration`: **16 passed**, 0 failed (9.50s) — includes `M6WorkspacesAndThemesTests`:
    - `WorkspaceService_CrudTabGroupsAndProfileIsolation`
    - `ThemePreferenceService_PersistsSettingsAndResolvesSystemTheme`
  - `Lightbringer.UITests`: **8 passed**, 0 failed (3.72s) — includes `SplitScreen_ToggleOnAndOff_DoesNotDisposeSecondaryTab` and `WorkspaceAndThemeCommands_IsolateTabsAndApplyTheme`.
  - **Total:** **67 passed**, 0 failed.
- **WPF Launch Verification (`Lightbringer.Desktop.exe`):**
  - **Result:** `Launched=True MainWindowTitle='Lightbringer Browser'`, closed cleanly without crash.

## Milestone M5 (`feature/m5-privacy`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`)
- **Release Build (`dotnet build Lightbringer.sln -c Release`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (21.18s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **43 passed**, 0 failed (3.09s) — includes `M5PrivacyHelpersTests.OriginHelper_NormalizesSchemeHostAndNonDefaultPort`.
  - `Lightbringer.Integration`: **14 passed**, 0 failed (9.94s) — includes `M5PrivacyAndPermissionsTests`:
    - `PermissionService_UpsertsPerOriginAndSkipsPrivateMode`
    - `ClearBrowsingDataService_ClearsOnlyTargetProfile`
  - `Lightbringer.UITests`: **6 passed**, 0 failed (4.42s) — includes `PrivateWindow_WritesZeroSessionRowsAndDeletesTempFolderOnClose` (verifying 0 session/permission writes and temp folder deletion on close).
  - **Total:** **63 passed**, 0 failed.
- **WPF Launch Verification (`Lightbringer.Desktop.exe`):**
  - **Result:** `Launched=True MainWindowTitle='Lightbringer Browser'`, closed cleanly without crash.

## Milestone M4 (`feature/m4-profiles`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`)
- **Release Build (`dotnet build Lightbringer.sln -c Release`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (13.70s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **39 passed**, 0 failed (1.99s).
  - `Lightbringer.Integration`: **12 passed**, 0 failed (7.07s) — includes `M4ProfileIsolationTests`:
    - `ProfileService_CrudUniqueDataFolderAndLastProfileDeleteGuard`
    - `ProfileIsolation_ZeroSqlDataOverlapAcrossProfiles` (bookmarks, history, downloads, search settings)
    - `ProfileRecovery_RecreatesMissingWebView2Folder`
    - `WebView2ProfileIsolation_ZeroCookieAndStorageOverlap` (real `WebView2BrowserEngine` STA test proving `document.cookie == ""` and `localStorage.getItem(...) == null` in Profile B after Profile A sets both on `127.0.0.1`).
  - `Lightbringer.UITests`: **5 passed**, 0 failed (1.99s) — includes `SwitchProfileCommand_DisposesOldTabsAndInitializesNewProfileFolder`.
  - **Total:** **56 passed**, 0 failed.
- **WPF Launch Verification (`Lightbringer.Desktop.exe`):**
  - **Result:** `Launched=True MainWindowTitle='Lightbringer Browser'`, closed cleanly without crash.

## Milestone M3 (`feature/m3-browsing`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`)
- **Release Build (`dotnet build Lightbringer.sln -c Release`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (20.15s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **39 passed**, 0 failed (2.29s) — `SecureUriValidatorTests`, `BrowserErrorPageBuilderTests`, `TabManagerTests`, `M3BrowsingHelpersTests` (`DangerousFileClassifier`, `{searchTerms}` formatting).
  - `Lightbringer.Integration`: **8 passed**, 0 failed (5.42s) — `LightbringerDbContextTests`, `PrivateTempSweeperTests`, `SessionSnapshotServiceTests`, `M3ServicesTests` (Bookmark CRUD/cascade/Netscape HTML round-trip + XSS/scheme filtering, History record/private-skip/range-delete, Download state transitions/private-skip, SearchEngineService preset/custom validation).
  - `Lightbringer.UITests`: **4 passed**, 0 failed (3.06s) — `MainWindowViewModelTests` (tab lifecycle, zoom clamping, dangerous download cancellation).
  - **Total:** **51 passed**, 0 failed.
- **WPF Launch Verification (`Lightbringer.Desktop.exe`):**
  - **Result:** `Launched=True MainWindowTitle='Lightbringer Browser'`, closed cleanly without crash.

## Milestone M2 (`feature/m2-tabs`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`)
- **Release Build (`dotnet build Lightbringer.sln -c Release`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (19.73s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **26 passed**, 0 failed (2.90s) — `SecureUriValidatorTests`, `BrowserErrorPageBuilderTests`, `TabManagerTests` (neighbor selection, LIFO reopen, pin/move partition bounds, wrap-around, duplicate).
  - `Lightbringer.Integration`: **4 passed**, 0 failed (5.73s) — `LightbringerDbContextTests`, `PrivateTempSweeperTests`, `SessionSnapshotServiceTests`.
  - `Lightbringer.UITests`: **4 passed**, 0 failed (3.96s) — `MainWindowViewModelTests` (10+ tabs lifecycle, `DisposeAsync()` verification, reopen closed tab, `NewWindowRequested` -> new tab, `NewWindowCommand`, clean-exit session save).
  - **Total:** **34 passed**, 0 failed.
- **WPF Launch Verification (`Lightbringer.Desktop.exe`):**
  - **Result:** `Launched=True MainWindowTitle='Lightbringer Browser'`, closed cleanly without crash.

## Milestone M1 (`feature/m1-shell`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`)
- **Release Build (`dotnet build Lightbringer.sln -c Release`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (20.47s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **21 passed**, 0 failed (4.11s) — `SecureUriValidatorTests`, `BrowserErrorPageBuilderTests`.
  - `Lightbringer.Integration`: **3 passed**, 0 failed (7.36s) — `LightbringerDbContextTests`, `PrivateTempSweeperTests`.
  - `Lightbringer.UITests`: **4 passed**, 0 failed (5.84s) — `MainWindowViewModelTests` (engine initialization with `AreHostObjectsAllowed = false`, navigation state transitions, error page rendering on failure, disallowed scheme cancellation).
  - **Total:** **28 passed**, 0 failed.
- **WPF Launch Verification (`Lightbringer.Desktop.exe`):**
  - **Result:** `Launched=True MainWindowTitle='Lightbringer Browser'`, closed cleanly without crash.

## Milestone M0 (`feature/m0-init`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`)
- **Vulnerability Check (`dotnet list Lightbringer.sln package --vulnerable --include-transitive`):**
  - 0 vulnerable packages across all 9 projects (`Core`, `Application`, `Storage`, `WebView2`, `Admin`, `Desktop`, `UnitTests`, `Integration`, `UITests`).
- **Release Build (`dotnet build Lightbringer.sln -c Release --no-restore`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (13.16s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **13 passed**, 0 failed (2.26s) — `SecureUriValidatorTests` (navigation/external URI scheme enforcement, address normalization, `AreHostObjectsAllowed` default false).
  - `Lightbringer.Integration`: **1 passed**, 0 failed (4.95s) — `LightbringerDbContextTests` (SQLite WAL mode, `PRAGMA foreign_keys = ON`, profile + workspace persistence).
  - `Lightbringer.UITests`: **1 passed**, 0 failed (2.92s) — `SmokeTests.MainWindowViewModel_HasExpectedDefaults`.
  - **Total:** **15 passed**, 0 failed.
