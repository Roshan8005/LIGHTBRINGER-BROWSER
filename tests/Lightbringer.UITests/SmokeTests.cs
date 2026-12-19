using Lightbringer.Application.Services;
using Lightbringer.Application.Tabs;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Desktop.Services;
using Lightbringer.Desktop.ViewModels;
using Lightbringer.Storage;
using Xunit;

namespace Lightbringer.UITests;

public sealed class MainWindowViewModelTests
{
    private sealed class TestBrowserEngine : IBrowserEngine
    {
        public BrowserEngineOptions? InitializedOptions { get; private set; }
        public Uri? LastNavigatedUri { get; private set; }
        public string? LastHtml { get; private set; }
        public bool IsDisposed { get; private set; }

        public Uri? CurrentUri { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public bool IsLoading { get; private set; }
        public bool CanGoBack { get; set; }
        public bool CanGoForward { get; set; }
        public bool IsMuted { get; set; }
        public bool IsPlayingAudio { get; set; }
        public double ZoomFactor { get; set; } = 1.0;

        public event EventHandler<NavigationEventArgs>? NavigationStarting;
        public event EventHandler<NavigationCompletedEventArgs>? NavigationCompleted;
        public event EventHandler<NewWindowRequestEventArgs>? NewWindowRequested;
        public event EventHandler<PermissionRequestEventArgs>? PermissionRequested;
        public event EventHandler<DownloadRequestEventArgs>? DownloadStarting;
        public event EventHandler<string>? TitleChanged;
        public event EventHandler<bool>? AudioStateChanged { add { } remove { } }
        public event EventHandler<string?>? StatusTextChanged { add { } remove { } }
        public event EventHandler<Uri?>? SourceChanged;

        public Task InitializeAsync(BrowserEngineOptions options, CancellationToken ct = default)
        {
            InitializedOptions = options;
            return Task.CompletedTask;
        }

        public Task NavigateAsync(Uri uri, CancellationToken ct = default)
        {
            LastNavigatedUri = uri;
            CurrentUri = uri;
            return Task.CompletedTask;
        }

        public Task NavigateToHtmlAsync(string html, CancellationToken ct = default)
        {
            LastHtml = html;
            return Task.CompletedTask;
        }

        public void GoBack() { }
        public void GoForward() { }
        public void Reload() { }
        public void Stop() { }
        public Task<string?> ExecuteScriptAsync(string script) => Task.FromResult<string?>(null);
        public Task<bool> TrySuspendAsync() => Task.FromResult(false);
        public Task ResumeAsync() => Task.CompletedTask;
        public Task<int> FindInPageAsync(string query, bool forward = true) => Task.FromResult(1);
        public Task PrintAsync() => Task.CompletedTask;
        public Task ClearBrowsingDataAsync() => Task.CompletedTask;

        public PermissionRequestEventArgs RaisePermissionRequested(string origin, PermissionKind kind)
        {
            var args = new PermissionRequestEventArgs(origin, kind, isUserInitiated: true);
            PermissionRequested?.Invoke(this, args);
            return args;
        }

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            return ValueTask.CompletedTask;
        }

        public NavigationEventArgs RaiseNavigationStarting(Uri uri)
        {
            IsLoading = true;
            var args = new NavigationEventArgs(uri, isUserInitiated: true, isRedirect: false);
            NavigationStarting?.Invoke(this, args);
            return args;
        }

        public void RaiseSourceChanged(Uri uri)
        {
            CurrentUri = uri;
            SourceChanged?.Invoke(this, uri);
        }

        public void RaiseNavigationCompleted(Uri uri, bool isSuccess, string? error = null)
        {
            IsLoading = false;
            NavigationCompleted?.Invoke(this, new NavigationCompletedEventArgs(uri, isSuccess, errorMessage: error));
        }

        public void RaiseTitleChanged(string title)
        {
            Title = title;
            TitleChanged?.Invoke(this, title);
        }

        public NewWindowRequestEventArgs RaiseNewWindowRequested(Uri uri)
        {
            var args = new NewWindowRequestEventArgs(uri, isUserInitiated: true);
            NewWindowRequested?.Invoke(this, args);
            return args;
        }

        public DownloadRequestEventArgs RaiseDownloadStarting(Uri uri, string fileName)
        {
            var args = new DownloadRequestEventArgs(uri, fileName, 1024);
            DownloadStarting?.Invoke(this, args);
            return args;
        }
    }

    private sealed class StubSessionSnapshotService : ISessionSnapshotService
    {
        public bool LastIsCleanExit { get; private set; }
        public int SaveCount { get; private set; }
        public SessionRecoveryInfo? PendingRecovery { get; set; }
        public Task SaveSnapshotAsync(string profileId, string workspaceId, IReadOnlyList<SessionTabSnapshot> tabs, string? windowBounds, bool isCleanExit, CancellationToken ct = default)
        {
            SaveCount++;
            LastIsCleanExit = isCleanExit;
            return Task.CompletedTask;
        }
        public Task MarkSessionStartedAsync(string profileId, string workspaceId, CancellationToken ct = default)
            => Task.CompletedTask;

        public Task<SessionRecoveryInfo?> GetUncleanExitRecoveryAsync(string profileId, CancellationToken ct = default) =>
            Task.FromResult(PendingRecovery);
        public Task MarkCleanExitAsync(string profileId, CancellationToken ct = default)
        {
            PendingRecovery = null;
            return Task.CompletedTask;
        }
    }

    private sealed class StubWindowService : IWindowService
    {
        public int OpenedWindows { get; private set; }
        public int OpenedPrivateWindows { get; private set; }
        public void OpenNewWindow(Uri? initialUri = null, string? profileId = null) => OpenedWindows++;
        public void OpenPrivateWindow(Uri? initialUri = null) => OpenedPrivateWindows++;
        public void OpenManageProfilesDialog(Func<Task> onClosedRefresh) { }
        public void OpenControlCenterWindow() { }
        public void OpenAdminPanelWindow() { }
    }

    private sealed class StubSearchEngineService : ISearchEngineService
    {
        public IReadOnlyList<SearchEnginePreset> GetBuiltInPresets() =>
            [new("duckduckgo", "DuckDuckGo", "https://duckduckgo.com/?q={searchTerms}")];
        public Task<SearchEnginePreset> GetActiveSearchEngineAsync(string profileId, CancellationToken ct = default) =>
            Task.FromResult(GetBuiltInPresets()[0]);
        public Task SetActiveSearchEngineAsync(string profileId, string presetId, string? customTemplate = null, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class StubBookmarkService : IBookmarkService
    {
        public Task<IReadOnlyList<BookmarkFolderEntity>> GetFoldersAsync(string profileId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<BookmarkFolderEntity>>([]);
        public Task<BookmarkFolderEntity> CreateFolderAsync(string profileId, string name, string? parentId = null, CancellationToken ct = default) => Task.FromResult(new BookmarkFolderEntity());
        public Task RenameFolderAsync(string folderId, string newName, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteFolderAsync(string folderId, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<BookmarkEntity>> GetBookmarksAsync(string profileId, string? folderId = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<BookmarkEntity>>([]);
        public Task<IReadOnlyList<BookmarkEntity>> SearchBookmarksAsync(string profileId, string query, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<BookmarkEntity>>([]);
        public Task<bool> IsBookmarkedAsync(string profileId, string url, CancellationToken ct = default) => Task.FromResult(false);
        public Task<BookmarkEntity> AddBookmarkAsync(string profileId, string title, string url, string? folderId = null, CancellationToken ct = default) => Task.FromResult(new BookmarkEntity());
        public Task UpdateBookmarkAsync(string bookmarkId, string title, string url, string? folderId = null, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteBookmarkAsync(string bookmarkId, CancellationToken ct = default) => Task.CompletedTask;
        public Task RemoveByUrlAsync(string profileId, string url, CancellationToken ct = default) => Task.CompletedTask;
        public Task<string> ExportNetscapeHtmlAsync(string profileId, CancellationToken ct = default) => Task.FromResult(string.Empty);
        public Task<int> ImportNetscapeHtmlAsync(string profileId, string htmlContent, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class StubHistoryService : IHistoryService
    {
        public Task RecordVisitAsync(string profileId, Uri uri, string title, bool isPrivate, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<HistoryEntryEntity>> SearchHistoryAsync(string profileId, string? query = null, DateTimeOffset? fromUtc = null, DateTimeOffset? toUtc = null, int limit = 200, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<HistoryEntryEntity>>([]);
        public Task DeleteEntryAsync(long entryId, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteRangeAsync(string profileId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default) => Task.CompletedTask;
        public Task ClearAllAsync(string profileId, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class StubDownloadManager : IDownloadManager
    {
        public Task<DownloadEntity> RegisterDownloadAsync(string profileId, Uri uri, string targetPath, long? totalBytes, bool isPrivate, CancellationToken ct = default) =>
            Task.FromResult(new DownloadEntity { Id = "dl-1", TargetPath = targetPath, Url = uri.AbsoluteUri, State = "InProgress" });
        public Task UpdateProgressAsync(string downloadId, long receivedBytes, long? totalBytes, DownloadState state, bool isPrivate, CancellationToken ct = default) =>
            Task.CompletedTask;
        public Task<IReadOnlyList<DownloadEntity>> GetDownloadsAsync(string profileId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DownloadEntity>>([]);
    }

    private sealed class StubDialogService : IDialogService
    {
        public bool ConfirmDangerousResult { get; set; }
        public PermissionPromptResult PermissionResult { get; set; } = new(PermissionDecision.Allow, true);
        public bool ConfirmDangerousDownload(string fileName, Uri sourceUri) => ConfirmDangerousResult;
        public bool ConfirmDeleteProfile(string profileName) => true;
        public PermissionPromptResult PromptPermission(string origin, PermissionKind kind) => PermissionResult;
        public ClearBrowsingDataOptions? PromptClearBrowsingData() => null;
        public string? ShowSaveHtmlDialog(string defaultFileName) => null;
        public string? ShowOpenHtmlDialog() => null;
    }

    private sealed class StubPermissionService : IPermissionService
    {
        public int SetCount { get; private set; }
        public Task<PermissionDecision?> GetDecisionAsync(string profileId, string origin, PermissionKind kind, CancellationToken ct = default) => Task.FromResult<PermissionDecision?>(null);
        public Task SetDecisionAsync(string profileId, string origin, PermissionKind kind, PermissionDecision decision, bool isPrivate, CancellationToken ct = default)
        {
            if (!isPrivate) SetCount++;
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<PermissionEntity>> GetPermissionsAsync(string profileId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PermissionEntity>>([]);
        public Task DeletePermissionAsync(string permissionId, CancellationToken ct = default) => Task.CompletedTask;
        public Task ClearPermissionsAsync(string profileId, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class StubClearBrowsingDataService : IClearBrowsingDataService
    {
        public Task ClearAsync(string profileId, ClearBrowsingDataOptions options, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class StubWorkspaceService : IWorkspaceService
    {
        private readonly List<WorkspaceEntity> _workspaces =
        [
            new WorkspaceEntity { Id = "default-ws", ProfileId = "default", Name = "Default Workspace" }
        ];

        public Task<WorkspaceEntity> EnsureDefaultWorkspaceAsync(string profileId, CancellationToken ct = default) =>
            Task.FromResult(_workspaces[0]);
        public Task<IReadOnlyList<WorkspaceEntity>> GetWorkspacesAsync(string profileId, bool includeArchived = false, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<WorkspaceEntity>>(_workspaces.ToList());
        public Task<WorkspaceEntity> CreateWorkspaceAsync(string profileId, string name, CancellationToken ct = default)
        {
            var ws = new WorkspaceEntity { Id = $"ws-{_workspaces.Count + 1}", ProfileId = profileId, Name = name };
            _workspaces.Add(ws);
            return Task.FromResult(ws);
        }
        public Task RenameWorkspaceAsync(string workspaceId, string newName, CancellationToken ct = default) => Task.CompletedTask;
        public Task SetArchivedAsync(string workspaceId, bool isArchived, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<TabGroupEntity>> GetTabGroupsAsync(string workspaceId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TabGroupEntity>>([]);
        public Task<TabGroupEntity> CreateTabGroupAsync(string workspaceId, string title, string colorHex = "#d97706", CancellationToken ct = default) =>
            Task.FromResult(new TabGroupEntity { Id = "grp-1", WorkspaceId = workspaceId, Title = title, ColorHex = colorHex });
        public Task UpdateTabGroupAsync(string groupId, string title, string colorHex, bool isCollapsed, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteTabGroupAsync(string groupId, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class StubThemePreferenceService : IThemePreferenceService
    {
        public Task<ThemeMode> GetThemeModeAsync(string profileId, CancellationToken ct = default) => Task.FromResult(ThemeMode.System);
        public Task SetThemeModeAsync(string profileId, ThemeMode mode, CancellationToken ct = default) => Task.CompletedTask;
        public ThemeMode ResolveEffectiveTheme(ThemeMode mode) => mode == ThemeMode.Light ? ThemeMode.Light : ThemeMode.Dark;
        public Task<TabLayoutMode> GetTabLayoutAsync(string profileId, CancellationToken ct = default) => Task.FromResult(TabLayoutMode.Horizontal);
        public Task SetTabLayoutAsync(string profileId, TabLayoutMode layout, CancellationToken ct = default) => Task.CompletedTask;
        public Task<string> GetHomepageAsync(string profileId, CancellationToken ct = default) => Task.FromResult("about:blank");
        public Task SetHomepageAsync(string profileId, string homepageUrl, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class StubThemeApplier : IAppThemeApplier
    {
        public ThemeMode? LastAppliedTheme { get; private set; }
        public void ApplyTheme(ThemeMode mode) => LastAppliedTheme = mode;
    }

    private sealed class StubEntitlementService : IEntitlementService
    {
        public EditionTier CurrentEdition => EditionTier.Free;
        public bool IsFeatureEnabled(string featureId) => true;
        public bool IsEditionEligible(EditionTier requiredTier) => true;
    }

    private sealed class StubProfileService : IProfileService
    {
        public List<ProfileEntity> Items { get; } =
        [
            new ProfileEntity { Id = "default", Name = "Default", AccentColor = "#0f2b4c", DataFolder = @"C:\temp\default\webview2", IsDefault = true },
            new ProfileEntity { Id = "prof-2", Name = "Work", AccentColor = "#0369a1", DataFolder = @"C:\temp\prof-2\webview2", IsDefault = false }
        ];

        public Task<ProfileEntity> EnsureDefaultProfileAsync(CancellationToken ct = default) => Task.FromResult(Items[0]);
        public Task<IReadOnlyList<ProfileEntity>> GetProfilesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProfileEntity>>(Items);
        public Task<ProfileEntity?> GetProfileAsync(string profileId, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(p => p.Id == profileId));
        public Task<ProfileEntity> CreateProfileAsync(string name, string icon = "globe", string accentColor = "#0f2b4c", CancellationToken ct = default) => Task.FromResult(Items[1]);
        public Task UpdateProfileAsync(string profileId, string name, string icon, string accentColor, CancellationToken ct = default) => Task.CompletedTask;
        public Task SetDefaultProfileAsync(string profileId, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteProfileAsync(string profileId, bool deleteDiskData = false, CancellationToken ct = default) => Task.CompletedTask;
        public void EnsureProfileFolderHealthy(ProfileEntity profile) { }
    }

    private static (MainWindowViewModel Vm, List<TestBrowserEngine> Engines, StubSessionSnapshotService Sessions, StubWindowService Windows, StubDialogService Dialogs, StubPermissionService Perms, StubThemeApplier ThemeApplier) CreateSut(string? customRoot = null)
    {
        var engines = new List<TestBrowserEngine>();
        var sessions = new StubSessionSnapshotService();
        var windows = new StubWindowService();
        var dialogs = new StubDialogService();
        var perms = new StubPermissionService();
        var themeApplier = new StubThemeApplier();
        var vm = new MainWindowViewModel(
            new TabManager(),
            () =>
            {
                var e = new TestBrowserEngine();
                engines.Add(e);
                return e;
            },
            new SecureUriValidator(),
            new BrowserPaths(customRoot),
            sessions,
            windows,
            new StubSearchEngineService(),
            new StubBookmarkService(),
            new StubHistoryService(),
            new StubDownloadManager(),
            dialogs,
            new StubProfileService(),
            perms,
            new StubClearBrowsingDataService(),
            new StubWorkspaceService(),
            new StubThemePreferenceService(),
            themeApplier,
            new StubEntitlementService());
        return (vm, engines, sessions, windows, dialogs, perms, themeApplier);
    }

    [Fact]
    public async Task InitializeAsync_CreatesFirstTabWithHostObjectsDisabled()
    {
        var (vm, engines, _, _, _, _, _) = CreateSut();
        await vm.InitializeAsync();

        Assert.Single(vm.Tabs);
        Assert.NotNull(vm.ActiveTab);
        Assert.False(engines[0].InitializedOptions!.AreHostObjectsAllowed);
        Assert.Equal(BrowserHomepageConstants.LocalHomepageHost, engines[0].InitializedOptions!.VirtualHostName);
        var loadedHomepage = engines[0].LastNavigatedUri?.AbsoluteUri == BrowserHomepageConstants.DefaultHomepageUrl ||
                             (engines[0].LastHtml?.Contains("LIGHTBRINGER BROWSER", StringComparison.Ordinal) ?? false);
        Assert.True(loadedHomepage);
    }

    [Fact]
    public async Task MultiTabLifecycle_ClosesActiveTabDisposesEngineAndReopensClosed()
    {
        var (vm, engines, sessions, windows, _, _, _) = CreateSut();
        await vm.InitializeAsync();

        for (var i = 0; i < 10; i++)
        {
            await vm.NewTabCommand.ExecuteAsync(null);
        }

        Assert.Equal(11, vm.Tabs.Count);
        var tabToClose = vm.Tabs[5];
        await vm.SelectTabCommand.ExecuteAsync(tabToClose);
        await vm.CloseTabCommand.ExecuteAsync(tabToClose);

        Assert.Equal(10, vm.Tabs.Count);
        Assert.True(((TestBrowserEngine)tabToClose.Engine).IsDisposed);
        await vm.ReopenClosedTabCommand.ExecuteAsync(null);
        Assert.Equal(11, vm.Tabs.Count);

        vm.NewWindowCommand.Execute(null);
        Assert.Equal(1, windows.OpenedWindows);

        await vm.SaveAndDisposeOnCloseAsync("0,0,1280,800");
        Assert.True(sessions.LastIsCleanExit);
        Assert.All(engines, e => Assert.True(e.IsDisposed));
    }

    [Fact]
    public async Task ZoomCommands_ClampAndUpdateDisplay()
    {
        var (vm, _, _, _, _, _, _) = CreateSut();
        await vm.InitializeAsync();

        vm.ZoomInCommand.Execute(null);
        Assert.Equal("110%", vm.ZoomPercentText);
        vm.ResetZoomCommand.Execute(null);
        Assert.Equal("100%", vm.ZoomPercentText);
    }

    [Fact]
    public async Task DangerousDownload_CancelsWhenUserDeclines()
    {
        var (vm, engines, _, _, dialogs, _, _) = CreateSut();
        await vm.InitializeAsync();

        dialogs.ConfirmDangerousResult = false;
        var args = engines[0].RaiseDownloadStarting(new Uri("https://example.com/setup.exe"), "setup.exe");
        Assert.True(args.Cancel);
        Assert.Empty(vm.Downloads);
    }

    [Fact]
    public async Task SwitchProfileCommand_DisposesOldTabsAndInitializesNewProfileFolder()
    {
        var (vm, engines, _, _, _, _, _) = CreateSut();
        await vm.InitializeAsync();
        Assert.Equal("default", vm.ActiveProfileId);

        var workProfile = vm.Profiles.First(p => p.Id == "prof-2");
        await vm.SwitchProfileCommand.ExecuteAsync(workProfile);

        Assert.Equal("prof-2", vm.ActiveProfileId);
        Assert.True(engines[0].IsDisposed);
        Assert.Contains("prof-2", engines[1].InitializedOptions!.UserDataFolder, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PrivateWindow_WritesZeroSessionRowsAndDeletesTempFolderOnClose()
    {
        var tempRoot = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LightbringerPrivUiTest", Guid.NewGuid().ToString("N"));
        var (vm, engines, sessions, _, _, perms, _) = CreateSut(tempRoot);

        await vm.InitializeAsync(isPrivate: true);
        Assert.True(vm.IsPrivateMode);
        Assert.True(engines[0].InitializedOptions!.IsPrivate);
        Assert.NotNull(vm.PrivateTempFolder);
        Assert.True(System.IO.Directory.Exists(vm.PrivateTempFolder));

        var permArgs = engines[0].RaisePermissionRequested("https://camera.example/call", PermissionKind.Camera);
        Assert.Equal(PermissionDecision.Allow, permArgs.Decision);
        Assert.Equal(0, perms.SetCount);

        await vm.SaveAndDisposeOnCloseAsync();
        Assert.Equal(0, sessions.SaveCount);
        Assert.True(engines[0].IsDisposed);
        Assert.False(System.IO.Directory.Exists(vm.PrivateTempFolder));

        if (System.IO.Directory.Exists(tempRoot)) System.IO.Directory.Delete(tempRoot, true);
    }

    [Fact]
    public async Task SplitScreen_ToggleOnAndOff_DoesNotDisposeSecondaryTab()
    {
        var (vm, engines, _, _, _, _, _) = CreateSut();
        await vm.InitializeAsync();

        await vm.ToggleSplitScreenCommand.ExecuteAsync(null);
        Assert.True(vm.IsSplitScreen);
        Assert.NotNull(vm.SplitSecondaryTab);
        Assert.NotEqual(vm.ActiveTab, vm.SplitSecondaryTab);

        var secondaryEngine = (TestBrowserEngine)vm.SplitSecondaryTab!.Engine;
        await vm.ToggleSplitScreenCommand.ExecuteAsync(null);
        Assert.False(vm.IsSplitScreen);
        Assert.Null(vm.SplitSecondaryTab);
        Assert.False(secondaryEngine.IsDisposed);
    }

    [Fact]
    public async Task WorkspaceAndThemeCommands_IsolateTabsAndApplyTheme()
    {
        var (vm, engines, _, _, _, _, themeApplier) = CreateSut();
        await vm.InitializeAsync();
        var ws1TabEngine = engines[0];

        vm.SelectedThemeMode = ThemeMode.Light;
        Assert.Equal(ThemeMode.Light, themeApplier.LastAppliedTheme);

        vm.ToggleTabLayoutCommand.Execute(null);
        Assert.True(vm.IsVerticalTabs);

        vm.NewWorkspaceName = "Work";
        await vm.CreateWorkspaceCommand.ExecuteAsync(null);
        Assert.Equal("Work", vm.ActiveWorkspace?.Name);
        Assert.Single(vm.Tabs);
        Assert.False(ws1TabEngine.IsDisposed);
    }

    [Fact]
    public async Task CrashRecovery_ShowsBannerAndRestoresTabsLazily()
    {
        var (vm, engines, sessions, _, _, _, _) = CreateSut();
        sessions.PendingRecovery = new SessionRecoveryInfo(
            "session-default",
            [
                new SessionTabSnapshot("r1", "https://first.example/", "First", 0, true, false),
                new SessionTabSnapshot("r2", "https://second.example/", "Second", 1, false, true),
                new SessionTabSnapshot("r3", "https://third.example/", "Third", 2, false, false)
            ],
            DateTimeOffset.UtcNow.ToString("O"));

        await vm.InitializeAsync();
        Assert.True(vm.HasCrashRecoveryBanner);

        await vm.RestorePreviousSessionCommand.ExecuteAsync(null);
        Assert.False(vm.HasCrashRecoveryBanner);
        Assert.Equal(3, vm.Tabs.Count);

        // Lazy restore: only active tab (r2) initialized immediately; r1 and r3 initialize when selected
        Assert.True(vm.Tabs[1].IsInitialized);
        Assert.False(vm.Tabs[0].IsInitialized);
        Assert.False(vm.Tabs[2].IsInitialized);

        await vm.SelectTabCommand.ExecuteAsync(vm.Tabs[0]);
        Assert.True(vm.Tabs[0].IsInitialized);
    }
}
