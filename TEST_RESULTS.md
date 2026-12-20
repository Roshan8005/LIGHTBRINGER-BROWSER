# TEST_RESULTS.md — Real Verification Evidence

## v1.1.0 Mobile Parity & Permanent Android Signing (`develop` @ Run `50580010759`) — 2026-12-20
- **GitHub Actions `Mobile Build (Android & iOS)` ([Run 50580010759](https://github.com/Roshan8005/LIGHTBRINGER-BROWSER/actions/runs/50580010759)):**
  - **Android APK (`net10.0-android`):** **PASSED** (`2m59s`, permanently signed with GitHub Secrets keystore)
    - `G:\Lightbringer-v1.0.1\Android\com.roshankumarsah.lightbringer-Signed.apk` — `40,375,672` bytes, SHA-256: `3ecf63d289c9dc942772dbcfff71ed39a2a2304febd57afae29b931dcfa3be0e`
  - **iOS Simulator (`net10.0-ios`):** **PASSED** (`15m33s`)
- **Windows Solution (`Lightbringer.sln`):** `0 Warning(s), 0 Error(s)`, **91/91 tests passed** (`UnitTests`: 56, `Integration`: 26, `UITests`: 9).

## v1.0.1 Performance, Crash-Recovery & Dependency Fixes (`feature/v1.0.1-fixes`) — 2026-12-20
- **Release Build (`dotnet build Lightbringer.sln -c Release`):** `Build succeeded. 0 Warning(s), 0 Error(s)` (`26.64s`).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build`):** **91 passed**, 0 failed (`UnitTests`: 56, `Integration`: 26, `UITests`: 9).
- **Live Performance & Crash Benchmark (`Lightbringer.Desktop.exe` v1.0.1 vs `64b23a3`):**
  - **Cold Startup (`MainWindowHandle` ready):** `3021 ms` (was `7259 ms`)
  - **Warm Relaunch:** `2439 ms` (was `3140 ms`)
  - **Idle RAM:** `170.4 MB` Working Set / `68.9 MB` Private (was `181.9 MB` / `78.1 MB`)
  - **Kill-Process 3s Post-Launch:** `is_clean_exit = 0` (was `1`), `GracefulExit = True`
- **Velopack `v1.0.1` Artifacts (`./artifacts/releases-v101/` & `G:\Lightbringer-v1.0.1\`):**
  - `LightbringerBrowser-win-Setup.exe` — `7f51c122ff7b0cf046855b339b80004418e97092f15edff66650ea68a968176a`
  - `LightbringerBrowser-win-Portable.zip` — `6e84cfa76f2fbc8bc85165a75b625e0bf24412527e9733a66399a0977d4988ad`
  - `LightbringerBrowser-1.0.1-full.nupkg` — `be45e31abf79665b0ed3bdb6a6a01a8183b8b554bc86a30fa6b36b77d48600fe`
  - `assets.win.json` — `32102869f7e91025adaca1db095248f167ece685cb56f4701a718897762d79c8`
  - `RELEASES` — `83b5b3e9da1e3064592b3f76057ad1d0a2894ab31d789a24ed2255337a213e2a`
  - `releases.win.json` — `7a9e889b16e0ca6af65d10049920fbbc3417a3a9ea9cd6382b5fa76d99273f52`

## TOTP Admin Panel (`feature/admin-panel-totp`) — 2026-12-19
- **Release Build (`dotnet build Lightbringer.sln -c Release`):** `Build succeeded. 0 Warning(s), 0 Error(s)` (15.84s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build`):** **86 passed**, 0 failed (`UnitTests`: 52, `Integration`: 25, `UITests`: 9).
- **Updated Velopack RC Artifacts (`./artifacts/releases/` & `G:\Lightbringer-v1.0.0\`):**
  - `LightbringerBrowser-win-Setup.exe` — `e8f9dbac09014da73d3a369ab1f30378228be1359ea35dfbd80fc656d1ec88fe`
  - `LightbringerBrowser-win-Portable.zip` — `17ddebb486331b677cc154215b55fed0462e56c2969ae06aa3cac38112a1fa3b`
  - `LightbringerBrowser-1.0.0-full.nupkg` — `0fb95bfebb71879136c1ef5e1b0c7d926dfb69b334d7d1b6054b6447ff4bd950`
  - `assets.win.json` — `797f98f30381dacbf54ef215d21444fb0916da160caa1da193fec8d0c8385a6a`
  - `RELEASES` — `59b1d19cfb1601d6c150a5411919d5d5d92c7d918b2a624d5f16d153b1e1e72d`
  - `releases.win.json` — `5fcd3f7d1b999cace6a0e1b42b5bbddf6724b181ef3cdf3f5d332fab104ce83b`

## Connected Platforms & Daily Refresh (`feature/taskbar-platforms`) — 2026-12-19
- **Release Build (`dotnet build Lightbringer.sln -c Release`):** `Build succeeded. 0 Warning(s), 0 Error(s)` (26.92s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):** **80 passed**, 0 failed (`UnitTests`: 47, `Integration`: 24, `UITests`: 9).
- **Updated Velopack RC Artifacts (`./artifacts/releases/` & `G:\Lightbringer-v1.0.0\`):**
  - `LightbringerBrowser-win-Setup.exe` — `645185ad6d800a0185e2c6404244de8511b37f6ed2c4169148e0da6a440e0310`
  - `LightbringerBrowser-win-Portable.zip` — `e9c8602424b0ea7d477f9590bceb0e66f64b6d6d711d982ef183c14f7f399286`
  - `LightbringerBrowser-1.0.0-full.nupkg` — `e6d9bfda1014feee7ae7ffb94b9e83390937002b0f2cbba8f6a3f4859236ea3d`
  - `assets.win.json` — `797f98f30381dacbf54ef215d21444fb0916da160caa1da193fec8d0c8385a6a`
  - `RELEASES` — `7c4f1cbf9ce4deba080f7b4debb321e67511767c6a8cbe69206758fe30841ce0`
  - `releases.win.json` — `e6a9ca29a04e8b21a9d422ddd9102617ddc2df85bb15a59f7942d34508a93cf4`

## Daily Tasks Drawer (`feature/homepage-taskbar`) — 2026-12-19
- **Release Build (`dotnet build Lightbringer.sln -c Release`):** `Build succeeded. 0 Warning(s), 0 Error(s)` (26.01s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):** **80 passed**, 0 failed (`UnitTests`: 47, `Integration`: 24, `UITests`: 9).
- **Updated Velopack RC Artifacts (`./artifacts/releases/` & `G:\Lightbringer-v1.0.0\`):**
  - `LightbringerBrowser-win-Setup.exe` — `7e3758cc7c77b49909174440e5e2bff1a2311f7b31622a5745afc5917ba11ff1`
  - `LightbringerBrowser-win-Portable.zip` — `7bc67284856397c5db7ad68799ae78fde24febf2f8ff6c73b0633fc3e7deee7c`
  - `LightbringerBrowser-1.0.0-full.nupkg` — `0e6d46edd8c4e34cc5f32fe8958ce4ed42785d4686242764f5fc19ab89283a71`

## LIGHTBRINGER GLOBAL Homepage (`feature/homepage-global`) — 2026-12-19
- **Release Build (`dotnet build Lightbringer.sln -c Release`):** `Build succeeded. 0 Warning(s), 0 Error(s)` (18.18s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **47 passed**, 0 failed (3.16s) — includes `BrowserHomepageConstantsTests.DefaultHomepageUri_UsesVirtualHttpsLocalHost`.
  - `Lightbringer.Integration`: **24 passed**, 0 failed (9.56s).
  - `Lightbringer.UITests`: **9 passed**, 0 failed (4.29s).
  - **Total:** **80 passed**, 0 failed.
- **Updated Velopack RC Artifacts (`./artifacts/releases/` & `G:\Lightbringer-v1.0.0\`):**
  - `LightbringerBrowser-win-Setup.exe` — `cdb74b3c0d71774999bcaa7d4c383a56a20994d883b417ec77fcc73d4275bb95`
  - `LightbringerBrowser-win-Portable.zip` — `cc9ab0bc3a8360363a9e93376abeb09586982f3a7aacd31f35a6cf803f6fd948`
  - `LightbringerBrowser-1.0.0-full.nupkg` — `a79fbea52cab7c796575556f001bf7025b5a2b1aa41845b14c7b0d6cc1f8260a`

## Milestone M9 / OSS Launch RC (`feature/v1-oss-launch`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`), Velopack CLI `1.2.161`
- **Release Build (`dotnet build Lightbringer.sln -c Release`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (24.72s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **46 passed**, 0 failed (3.81s)
  - `Lightbringer.Integration`: **24 passed**, 0 failed (11.40s)
  - `Lightbringer.UITests`: **9 passed**, 0 failed (4.44s)
  - **Total:** **79 passed**, 0 failed.
- **Self-Contained Publish & Velopack Pack (`win-x64`):**
  - `LightbringerBrowser-win-Setup.exe` (`79,285,800` bytes) — `d9060c802f70d62bc1a2b40d129a5982fae0ce2a222c7d369f09e442240a2e1e`
  - `LightbringerBrowser-win-Portable.zip` (`71,770,679` bytes) — `fa1726d7601fcfe806fac20c351e43e9f998848eae06768a8c446769e4697cae`
  - `LightbringerBrowser-1.0.0-full.nupkg` (`71,771,688` bytes) — `fb011b5be6bdabd23e6f33b75a9a4ce8ac1a35107a61d98c1796c9101a19ca1e`
  - `RELEASES` (`89` bytes) — `dc9b268206ddce850aa51895118eb34331e98ae500cc6b6d4d6f3785f0c941ec`
  - `releases.win.json` (`272` bytes) — `4804dac8eb561e16f50ccb625736ba656448d2cfbef4d35375832ea569c2af16`
  - `assets.win.json` (`229` bytes) — `ede34213d03ad928d7c11d1066755d3345507f298ebcab400890418ec00f9d8d`

## Milestone M9 (`feature/m9-release`) — 2026-12-19
- **Environment:** Windows 10.0.26300 (`win-x64`), .NET SDK `10.0.405` (.NET Runtime `10.0.16`), Velopack CLI `1.2.161`
- **Vulnerability Audit (`dotnet list Lightbringer.sln package --vulnerable --include-transitive`):**
  - **0 vulnerable packages** across all 9 projects (`Core`, `Application`, `Storage`, `WebView2`, `Admin`, `Desktop`, `UnitTests`, `Integration`, `UITests`).
- **Release Build (`dotnet build Lightbringer.sln -c Release --no-restore`):**
  - **Result:** `Build succeeded. 0 Warning(s), 0 Error(s)` (19.61s).
- **Test Execution (`dotnet test Lightbringer.sln -c Release --no-build --verbosity normal`):**
  - `Lightbringer.UnitTests`: **46 passed**, 0 failed (3.38s)
  - `Lightbringer.Integration`: **24 passed**, 0 failed (11.83s)
  - `Lightbringer.UITests`: **9 passed**, 0 failed (4.90s)
  - **Total:** **79 passed**, 0 failed.
- **Self-Contained Publish & Velopack Pack (`win-x64`):**
  - `dotnet publish src/Lightbringer.Desktop -c Release -r win-x64 --self-contained true -o ./artifacts/publish/win-x64` -> succeeded.
  - `vpk pack --packId LightbringerBrowser --packVersion 1.0.0 --packDir ./artifacts/publish/win-x64 --mainExe Lightbringer.Desktop.exe --outputDir ./artifacts/releases` -> succeeded (`Verified VelopackApp.Run()`).
  - **Artifacts & SHA-256 (`./artifacts/releases/SHA256SUMS.txt`):**
    - `LightbringerBrowser-win-Setup.exe` (`79,284,010` bytes) — `18cd268b4d7f28c0d988f27c660472a205a8b4be5e44ee5a9efc2e9f7b5376a0`
    - `LightbringerBrowser-win-Portable.zip` (`71,768,889` bytes) — `a6391f5005a2e003f27b9b203cc72a08368644fa3acb73213546994df6ce4d06`
    - `LightbringerBrowser-1.0.0-full.nupkg` (`71,769,898` bytes) — `0da0de81904f0cc34349f28bd6d5d765a5428d6aee5fa2b28bb763910fe5ac30`
    - `RELEASES` (`89` bytes) — `63cb585ab1d223864eaa683bee29aa4408d450efe69c0ce4687f9c2f051d55b5`
    - `releases.win.json` (`272` bytes) — `7938a88293e55ef70479bcbb7c6622c72a3ae48dfbc09149b087a0d57f62967f`
    - `assets.win.json` (`229` bytes) — `ede34213d03ad928d7c11d1066755d3345507f298ebcab400890418ec00f9d8d`
- **Published Binary Smoke Test (`./artifacts/publish/win-x64/Lightbringer.Desktop.exe`):**
  - **Result:** `PublishedBinaryLaunched=True MainWindowTitle='Lightbringer Browser' GracefulExited=True`.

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
