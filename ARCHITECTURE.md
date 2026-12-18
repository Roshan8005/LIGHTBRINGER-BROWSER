# ARCHITECTURE.md — LIGHTBRINGER BROWSER

## 4-Layer Modular Architecture
1. **Desktop Presentation (`Lightbringer.Desktop`):** WPF windows, smart address bar, horizontal/vertical tabs, split-screen, themes, settings, read-only Phase 1 Control Center UI, Velopack bootstrap.
2. **Application Core (`Lightbringer.Application` + `Lightbringer.Core`):** Tab/window orchestration, session snapshots, crash recovery, `IBrowserEngine`, `IEntitlementService`, domain entities.
3. **Business Modules (`Lightbringer.Admin` + services in Application):** Profiles, workspaces, bookmarks, history, downloads, permissions, feature registry, append-only audit log.
4. **Infrastructure (`Lightbringer.WebView2` + `Lightbringer.Storage`):** WebView2 1.0.4402.50 adapter, EF Core SQLite 10.0.16 (WAL mode, FK ON), Windows DPAPI wrapper, Velopack updater.

## Phase 1 Lean Solution Structure (6 src + 3 tests)
- `src/Lightbringer.Core` — Entities, enums, `IBrowserEngine`, interfaces (zero UI/DB deps)
- `src/Lightbringer.Application` — Coordinators, commands, session & profile rules
- `src/Lightbringer.Storage` — `LightbringerDbContext`, migrations, DPAPI vault
- `src/Lightbringer.WebView2` — `WebView2BrowserEngine : IBrowserEngine`, permissions, downloads
- `src/Lightbringer.Admin` — Feature registry, config defaults, audit logger (LCC)
- `src/Lightbringer.Desktop` — WPF UI, MVVM ViewModels (`CommunityToolkit.Mvvm`), Velopack hook
- `tests/Lightbringer.UnitTests` | `tests/Lightbringer.Integration` | `tests/Lightbringer.UITests`

## WebView2 Feasibility Matrix
- **Native:** Core navigation, PDF, print, fullscreen, audio/video, `UserDataFolder` profile isolation.
- **App-Level:** Private mode (temp folder + skip SQLite + startup sweeper), permissions (`PermissionRequested`), download manager (`DownloadStarting`), ad blocking (`WebResourceRequested`), per-profile proxy (`--proxy-server`), DPAPI vault.
- **Partial:** Unpacked extensions (`CoreWebView2Profile.AddBrowserExtensionAsync`), idle tab suspension (`TrySuspendAsync` + unload fallback).

## Storage Paths
- Database: `%LOCALAPPDATA%\Lightbringer\data\lightbringer.db` (WAL, FK ON)
- Profile UDF: `%LOCALAPPDATA%\Lightbringer\profiles\{profile_id}\webview2\`
- Private Temp: `%LOCALAPPDATA%\Lightbringer\TempPrivate\{guid}\` (swept on exit & startup)

## Core `IBrowserEngine` Contract
```csharp
public interface IBrowserEngine : IAsyncDisposable
{
    Uri? CurrentUri { get; }
    string Title { get; }
    bool IsLoading { get; }
    bool CanGoBack { get; }
    bool CanGoForward { get; }
    bool IsMuted { get; set; }
    double ZoomFactor { get; set; }

    event EventHandler<NavigationEventArgs>? NavigationStarting;
    event EventHandler<NavigationCompletedEventArgs>? NavigationCompleted;
    event EventHandler<NewWindowRequestEventArgs>? NewWindowRequested;
    event EventHandler<PermissionRequestEventArgs>? PermissionRequested;
    event EventHandler<DownloadRequestEventArgs>? DownloadStarting;
    event EventHandler<string>? TitleChanged;
    event EventHandler<bool>? AudioStateChanged;

    Task InitializeAsync(BrowserEngineOptions options, CancellationToken ct = default);
    Task NavigateAsync(Uri uri, CancellationToken ct = default);
    void GoBack();
    void GoForward();
    void Reload();
    void Stop();
    Task<string?> ExecuteScriptAsync(string script);
    Task<bool> TrySuspendAsync();
    Task ResumeAsync();
    Task<int> FindInPageAsync(string query, bool forward = true);
    Task PrintAsync();
}
```
