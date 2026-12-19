using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lightbringer.Application.Services;
using Lightbringer.Application.Tabs;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Desktop.Services;

namespace Lightbringer.Desktop.ViewModels;

public enum SideDrawerKind
{
    None = 0,
    Bookmarks = 1,
    History = 2,
    Downloads = 3,
    Profiles = 4,
    Permissions = 5,
    Settings = 6
}

/// <summary>
/// Coordinates tabs, bookmarks, history, downloads, search engine selection, page utilities, and session snapshots.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly ITabManager _tabManager;
    private readonly Func<IBrowserEngine> _engineFactory;
    private readonly ISecureUriValidator _uriValidator;
    private readonly IBrowserPaths _paths;
    private readonly ISessionSnapshotService _sessionSnapshotService;
    private readonly IWindowService _windowService;
    private readonly ISearchEngineService _searchEngineService;
    private readonly IBookmarkService _bookmarkService;
    private readonly IHistoryService _historyService;
    private readonly IDownloadManager _downloadManager;
    private readonly IDialogService _dialogService;
    private readonly IProfileService _profileService;
    private readonly IPermissionService _permissionService;
    private readonly IClearBrowsingDataService _clearBrowsingDataService;
    private readonly IWorkspaceService _workspaceService;
    private readonly IThemePreferenceService _themePreferenceService;
    private readonly IAppThemeApplier _themeApplier;
    private readonly IEntitlementService _entitlementService;
    private readonly List<TabViewModel> _allTabs = new();
    private CancellationTokenSource? _snapshotDebounceCts;
    private CancellationTokenSource? _suspensionTimerCts;
    private SessionRecoveryInfo? _pendingRecovery;
    private bool _isInitialized;
    private bool _isClosing;

    public MainWindowViewModel(
        ITabManager tabManager,
        Func<IBrowserEngine> engineFactory,
        ISecureUriValidator uriValidator,
        IBrowserPaths paths,
        ISessionSnapshotService sessionSnapshotService,
        IWindowService windowService,
        ISearchEngineService searchEngineService,
        IBookmarkService bookmarkService,
        IHistoryService historyService,
        IDownloadManager downloadManager,
        IDialogService dialogService,
        IProfileService profileService,
        IPermissionService permissionService,
        IClearBrowsingDataService clearBrowsingDataService,
        IWorkspaceService workspaceService,
        IThemePreferenceService themePreferenceService,
        IAppThemeApplier themeApplier,
        IEntitlementService entitlementService)
    {
        _tabManager = tabManager;
        _engineFactory = engineFactory;
        _uriValidator = uriValidator;
        _paths = paths;
        _sessionSnapshotService = sessionSnapshotService;
        _windowService = windowService;
        _searchEngineService = searchEngineService;
        _bookmarkService = bookmarkService;
        _historyService = historyService;
        _downloadManager = downloadManager;
        _dialogService = dialogService;
        _profileService = profileService;
        _permissionService = permissionService;
        _clearBrowsingDataService = clearBrowsingDataService;
        _workspaceService = workspaceService;
        _themePreferenceService = themePreferenceService;
        _themeApplier = themeApplier;
        _entitlementService = entitlementService;

        foreach (var preset in _searchEngineService.GetBuiltInPresets())
        {
            SearchEnginePresets.Add(preset);
        }

        _selectedSearchEngine = SearchEnginePresets.FirstOrDefault();
    }

    public ObservableCollection<TabViewModel> Tabs { get; } = new();
    public ObservableCollection<SearchEnginePreset> SearchEnginePresets { get; } = new();
    public ObservableCollection<BookmarkEntity> Bookmarks { get; } = new();
    public ObservableCollection<HistoryEntryEntity> HistoryEntries { get; } = new();
    public ObservableCollection<DownloadItemViewModel> Downloads { get; } = new();
    public ObservableCollection<ProfileEntity> Profiles { get; } = new();
    public ObservableCollection<PermissionEntity> Permissions { get; } = new();
    public ObservableCollection<WorkspaceEntity> Workspaces { get; } = new();
    public ObservableCollection<TabGroupEntity> TabGroups { get; } = new();

    public IReadOnlyList<ThemeMode> ThemeModes { get; } = [ThemeMode.System, ThemeMode.Light, ThemeMode.Dark];
    public IReadOnlyList<TabLayoutMode> TabLayouts { get; } = [TabLayoutMode.Horizontal, TabLayoutMode.Vertical];

    [ObservableProperty]
    private WorkspaceEntity? _activeWorkspace;

    [ObservableProperty]
    private string _newWorkspaceName = string.Empty;

    [ObservableProperty]
    private string _newTabGroupTitle = string.Empty;

    [ObservableProperty]
    private ThemeMode _selectedThemeMode = ThemeMode.System;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHorizontalTabs))]
    [NotifyPropertyChangedFor(nameof(IsVerticalTabs))]
    private TabLayoutMode _selectedTabLayout = TabLayoutMode.Horizontal;

    [ObservableProperty]
    private string _homepageUrl = BrowserHomepageConstants.DefaultHomepageUrl;

    [ObservableProperty]
    private bool _isSplitScreen;

    [ObservableProperty]
    private bool _hasCrashRecoveryBanner;

    [ObservableProperty]
    private string _crashRecoveryMessage = string.Empty;

    [ObservableProperty]
    private TabViewModel? _splitSecondaryTab;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrimaryPaneFocused))]
    [NotifyPropertyChangedFor(nameof(IsSecondaryPaneFocused))]
    private int _focusedSplitPane;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HeaderBackground))]
    [NotifyPropertyChangedFor(nameof(TabStripBackground))]
    private bool _isPrivateMode;

    public string? PrivateTempFolder { get; private set; }
    public string HeaderBackground => IsPrivateMode ? "#1e1b4b" : "#1e293b";
    public string TabStripBackground => IsPrivateMode ? "#17153b" : "#0b1220";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveProfileName))]
    [NotifyPropertyChangedFor(nameof(ActiveProfileAccent))]
    [NotifyPropertyChangedFor(nameof(ActiveProfileInitial))]
    private ProfileEntity? _activeProfile;

    [ObservableProperty]
    private TabViewModel? _activeTab;

    [ObservableProperty]
    private string _windowTitle = "Lightbringer Browser";

    [ObservableProperty]
    private string _addressText = string.Empty;

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReloadOrStopGlyph))]
    [NotifyPropertyChangedFor(nameof(ReloadOrStopTooltip))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
    private bool _canGoBack;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GoForwardCommand))]
    private bool _canGoForward;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BookmarkStarGlyph))]
    private bool _isCurrentPageBookmarked;

    [ObservableProperty]
    private SearchEnginePreset? _selectedSearchEngine;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDrawerOpen))]
    [NotifyPropertyChangedFor(nameof(IsBookmarksDrawerVisible))]
    [NotifyPropertyChangedFor(nameof(IsHistoryDrawerVisible))]
    [NotifyPropertyChangedFor(nameof(IsDownloadsDrawerVisible))]
    [NotifyPropertyChangedFor(nameof(IsProfilesDrawerVisible))]
    [NotifyPropertyChangedFor(nameof(IsPermissionsDrawerVisible))]
    [NotifyPropertyChangedFor(nameof(IsSettingsDrawerVisible))]
    private SideDrawerKind _activeDrawer = SideDrawerKind.None;

    [ObservableProperty]
    private string _bookmarkSearchQuery = string.Empty;

    [ObservableProperty]
    private string _historySearchQuery = string.Empty;

    [ObservableProperty]
    private bool _isFindBarOpen;

    [ObservableProperty]
    private string _findQuery = string.Empty;

    [ObservableProperty]
    private string _findStatusText = string.Empty;

    [ObservableProperty]
    private string _zoomPercentText = "100%";

    public string ReloadOrStopGlyph => IsLoading ? "✕" : "↻";
    public string ReloadOrStopTooltip => IsLoading ? "Stop loading (Esc)" : "Reload page (Ctrl+R)";
    public string BookmarkStarGlyph => IsCurrentPageBookmarked ? "★" : "☆";
    public bool IsDrawerOpen => ActiveDrawer != SideDrawerKind.None;
    public bool IsBookmarksDrawerVisible => ActiveDrawer == SideDrawerKind.Bookmarks;
    public bool IsHistoryDrawerVisible => ActiveDrawer == SideDrawerKind.History;
    public bool IsDownloadsDrawerVisible => ActiveDrawer == SideDrawerKind.Downloads;
    public bool IsProfilesDrawerVisible => ActiveDrawer == SideDrawerKind.Profiles;
    public bool IsPermissionsDrawerVisible => ActiveDrawer == SideDrawerKind.Permissions;
    public bool IsSettingsDrawerVisible => ActiveDrawer == SideDrawerKind.Settings;
    public bool IsHorizontalTabs => SelectedTabLayout == TabLayoutMode.Horizontal;
    public bool IsVerticalTabs => SelectedTabLayout == TabLayoutMode.Vertical;
    public bool IsPrimaryPaneFocused => FocusedSplitPane == 0;
    public bool IsSecondaryPaneFocused => FocusedSplitPane == 1;

    public string ActiveProfileId => ActiveProfile?.Id ?? "default";
    private string ActiveWorkspaceId => ActiveWorkspace?.Id ?? (ActiveProfileId == "default" ? "default-ws" : $"ws-{ActiveProfileId}");
    public string ActiveProfileName => ActiveProfile?.Name ?? "Default";
    public string ActiveProfileAccent => ActiveProfile?.AccentColor ?? "#0f2b4c";
    public string ActiveProfileInitial => string.IsNullOrWhiteSpace(ActiveProfileName) ? "D" : ActiveProfileName[..1].ToUpperInvariant();

    partial void OnSelectedSearchEngineChanged(SearchEnginePreset? value)
    {
        if (value is not null && _isInitialized)
        {
            _ = _searchEngineService.SetActiveSearchEngineAsync(ActiveProfileId, value.Id);
        }
    }

    partial void OnBookmarkSearchQueryChanged(string value) => _ = RefreshBookmarksAsync();
    partial void OnHistorySearchQueryChanged(string value) => _ = RefreshHistoryAsync();

    partial void OnSelectedThemeModeChanged(ThemeMode value)
    {
        _themeApplier.ApplyTheme(value);
        if (_isInitialized && !IsPrivateMode)
        {
            _ = _themePreferenceService.SetThemeModeAsync(ActiveProfileId, value);
        }
    }

    partial void OnSelectedTabLayoutChanged(TabLayoutMode value)
    {
        if (_isInitialized && !IsPrivateMode)
        {
            _ = _themePreferenceService.SetTabLayoutAsync(ActiveProfileId, value);
        }
    }

    partial void OnHomepageUrlChanged(string value)
    {
        if (_isInitialized && !IsPrivateMode)
        {
            _ = _themePreferenceService.SetHomepageAsync(ActiveProfileId, value);
        }
    }

    public async Task InitializeAsync(Uri? initialUri = null, string? profileId = null, bool isPrivate = false, CancellationToken ct = default)
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;
        IsPrivateMode = isPrivate;

        if (isPrivate)
        {
            _themeApplier.ApplyTheme(ThemeMode.Dark);
            PrivateTempFolder = _paths.CreatePrivateTempFolder();
            await CreateAndActivateTabAsync(initialUri, ct);
            return;
        }

        var defaultProfile = await _profileService.EnsureDefaultProfileAsync(ct);
        await RefreshProfilesListAsync(ct);

        ActiveProfile = (!string.IsNullOrWhiteSpace(profileId)
            ? Profiles.FirstOrDefault(p => p.Id == profileId)
            : null) ?? defaultProfile;

        _profileService.EnsureProfileFolderHealthy(ActiveProfile);
        await LoadProfilePreferencesAndWorkspacesAsync(ct);
        await LoadExistingDownloadsAsync(ct);

        _pendingRecovery = await _sessionSnapshotService.GetUncleanExitRecoveryAsync(ActiveProfileId, ct);
        if (_pendingRecovery is not null)
        {
            HasCrashRecoveryBanner = true;
            CrashRecoveryMessage = $"Lightbringer closed unexpectedly with {_pendingRecovery.Tabs.Count} tab(s) open.";
        }

        await _sessionSnapshotService.MarkSessionStartedAsync(ActiveProfileId, ActiveWorkspaceId, ct);
        await CreateAndActivateTabAsync(initialUri, ct);
        StartIdleSuspensionLoop();
    }

    [RelayCommand]
    private async Task RestorePreviousSessionAsync()
    {
        var recovery = _pendingRecovery;
        _pendingRecovery = null;
        HasCrashRecoveryBanner = false;
        if (recovery is null || recovery.Tabs.Count == 0)
        {
            return;
        }

        // Dispose current placeholder tabs before restoring
        foreach (var tab in _allTabs.ToList())
        {
            _tabManager.CloseTab(tab.Id);
            UnhookTab(tab);
            await tab.DisposeAsync();
        }

        _allTabs.Clear();
        Tabs.Clear();

        TabViewModel? tabToActivate = null;
        foreach (var snap in recovery.Tabs)
        {
            Uri.TryCreate(snap.Url, UriKind.Absolute, out var uri);
            if (uri is not null && uri.Scheme.Equals("about", StringComparison.OrdinalIgnoreCase))
            {
                uri = null;
            }

            var model = _tabManager.CreateTab(uri, snap.Title, snap.IsPinned, activate: snap.IsActive);
            model.WorkspaceId = string.IsNullOrWhiteSpace(snap.WorkspaceId) ? ActiveWorkspaceId : snap.WorkspaceId;
            model.TabGroupId = snap.TabGroupId;
            var vm = CreateTabViewModel(model);
            if (snap.IsActive || tabToActivate is null)
            {
                tabToActivate = vm;
            }
        }

        SyncTabsOrder();
        if (tabToActivate is not null)
        {
            // Lazy restore: only active tab initializes WebView2 immediately; background tabs initialize when focused.
            await ActivateTabAsync(tabToActivate);
        }

        ScheduleSessionSave();
    }

    [RelayCommand]
    private async Task DismissCrashRecoveryAsync()
    {
        _pendingRecovery = null;
        HasCrashRecoveryBanner = false;
        await _sessionSnapshotService.MarkCleanExitAsync(ActiveProfileId);
        ScheduleSessionSave();
    }

    [RelayCommand]
    private async Task NewTabAsync() => await CreateAndActivateTabAsync(initialUri: null);

    [RelayCommand]
    private async Task CloseTabAsync(TabViewModel? tab)
    {
        var target = tab ?? ActiveTab;
        if (target is null)
        {
            return;
        }

        var result = _tabManager.CloseTab(target.Id);
        if (result is null)
        {
            return;
        }

        UnhookTab(target);
        _allTabs.Remove(target);
        Tabs.Remove(target);
        if (SplitSecondaryTab == target)
        {
            SplitSecondaryTab = null;
            IsSplitScreen = false;
            FocusedSplitPane = 0;
        }

        await target.DisposeAsync();

        if (Tabs.Count == 0)
        {
            await CreateAndActivateTabAsync(initialUri: null);
            return;
        }

        if (result.NextActiveTab is not null && result.NextActiveTab.WorkspaceId == ActiveWorkspaceId)
        {
            var nextVm = Tabs.FirstOrDefault(t => t.Id == result.NextActiveTab.Id) ?? Tabs.FirstOrDefault();
            if (nextVm is not null)
            {
                await ActivateTabAsync(nextVm);
            }
        }
        else if (Tabs.FirstOrDefault() is { } fallback)
        {
            await ActivateTabAsync(fallback);
        }

        ScheduleSessionSave();
    }

    [RelayCommand]
    private async Task ReopenClosedTabAsync()
    {
        var reopened = _tabManager.ReopenClosedTab();
        if (reopened is null)
        {
            return;
        }

        var vm = CreateTabViewModel(reopened);
        SyncTabsOrder();
        await ActivateTabAsync(vm);
        ScheduleSessionSave();
    }

    [RelayCommand]
    private async Task DuplicateTabAsync(TabViewModel? tab)
    {
        var target = tab ?? ActiveTab;
        if (target is null)
        {
            return;
        }

        var dupModel = _tabManager.DuplicateTab(target.Id);
        if (dupModel is null)
        {
            return;
        }

        var vm = CreateTabViewModel(dupModel);
        SyncTabsOrder();
        await ActivateTabAsync(vm);
        ScheduleSessionSave();
    }

    [RelayCommand]
    private async Task SelectTabAsync(TabViewModel? tab)
    {
        if (tab is null || !_tabManager.SelectTab(tab.Id))
        {
            return;
        }

        await ActivateTabAsync(tab);
    }

    [RelayCommand]
    private async Task NextTabAsync()
    {
        var next = _tabManager.SelectNextTab();
        if (next is not null && Tabs.FirstOrDefault(t => t.Id == next.Id) is { } vm)
        {
            await ActivateTabAsync(vm);
        }
    }

    [RelayCommand]
    private async Task PreviousTabAsync()
    {
        var prev = _tabManager.SelectPreviousTab();
        if (prev is not null && Tabs.FirstOrDefault(t => t.Id == prev.Id) is { } vm)
        {
            await ActivateTabAsync(vm);
        }
    }

    [RelayCommand]
    private void TogglePinTab(TabViewModel? tab)
    {
        var target = tab ?? ActiveTab;
        if (target is null || !_tabManager.TogglePin(target.Id))
        {
            return;
        }

        target.IsPinned = target.Model.IsPinned;
        SyncTabsOrder();
        ScheduleSessionSave();
    }

    [RelayCommand]
    private void ToggleMuteTab(TabViewModel? tab) => (tab ?? ActiveTab)?.ToggleMute();

    [RelayCommand]
    private void MoveTabLeft(TabViewModel? tab)
    {
        var target = tab ?? ActiveTab;
        if (target is null) return;
        var index = Tabs.IndexOf(target);
        if (index > 0) MoveTab(index, index - 1);
    }

    [RelayCommand]
    private void MoveTabRight(TabViewModel? tab)
    {
        var target = tab ?? ActiveTab;
        if (target is null) return;
        var index = Tabs.IndexOf(target);
        if (index >= 0 && index < Tabs.Count - 1) MoveTab(index, index + 1);
    }

    public bool MoveTab(int oldIndex, int newIndex)
    {
        if (!_tabManager.MoveTab(oldIndex, newIndex))
        {
            return false;
        }

        SyncTabsOrder();
        ScheduleSessionSave();
        return true;
    }

    [RelayCommand]
    private void NewWindow() => _windowService.OpenNewWindow(profileId: ActiveProfileId);

    [RelayCommand]
    private void NewPrivateWindow() => _windowService.OpenPrivateWindow();

    [RelayCommand]
    private async Task TogglePermissionsPanelAsync()
    {
        ActiveDrawer = ActiveDrawer == SideDrawerKind.Permissions ? SideDrawerKind.None : SideDrawerKind.Permissions;
        if (IsPermissionsDrawerVisible && !IsPrivateMode)
        {
            await RefreshPermissionsAsync();
        }
    }

    [RelayCommand]
    private async Task DeletePermissionAsync(PermissionEntity? perm)
    {
        if (perm is null || IsPrivateMode) return;
        await _permissionService.DeletePermissionAsync(perm.Id);
        await RefreshPermissionsAsync();
    }

    [RelayCommand]
    private async Task ClearPermissionsAsync()
    {
        if (IsPrivateMode) return;
        await _permissionService.ClearPermissionsAsync(ActiveProfileId);
        await RefreshPermissionsAsync();
        StatusText = "Site permissions cleared";
    }

    [RelayCommand]
    private void ToggleSettingsPanel()
    {
        ActiveDrawer = ActiveDrawer == SideDrawerKind.Settings ? SideDrawerKind.None : SideDrawerKind.Settings;
    }

    [RelayCommand]
    private void OpenControlCenter() => _windowService.OpenControlCenterWindow();

    [RelayCommand]
    private void OpenAdminPanel() => _windowService.OpenAdminPanelWindow();

    [RelayCommand]
    private void ToggleTabLayout()
    {
        SelectedTabLayout = SelectedTabLayout == TabLayoutMode.Horizontal
            ? TabLayoutMode.Vertical
            : TabLayoutMode.Horizontal;
    }

    [RelayCommand]
    private async Task ToggleSplitScreenAsync()
    {
        if (IsSplitScreen)
        {
            IsSplitScreen = false;
            SplitSecondaryTab = null;
            FocusedSplitPane = 0;
            return;
        }

        var candidate = Tabs.FirstOrDefault(t => t != ActiveTab);
        if (candidate is null)
        {
            var model = _tabManager.CreateTab(null, activate: false);
            model.WorkspaceId = ActiveWorkspaceId;
            candidate = CreateTabViewModel(model);
            SyncTabsOrder();
            await candidate.EnsureInitializedAsync();
        }

        SplitSecondaryTab = candidate;
        IsSplitScreen = true;
        FocusedSplitPane = 0;
    }

    [RelayCommand]
    private void FocusSplitPane(int paneIndex)
    {
        FocusedSplitPane = paneIndex == 1 && IsSplitScreen ? 1 : 0;
    }

    [RelayCommand]
    private async Task CreateWorkspaceAsync()
    {
        if (IsPrivateMode || string.IsNullOrWhiteSpace(NewWorkspaceName)) return;
        var ws = await _workspaceService.CreateWorkspaceAsync(ActiveProfileId, NewWorkspaceName);
        NewWorkspaceName = string.Empty;
        await RefreshWorkspacesAsync();
        await SwitchWorkspaceAsync(Workspaces.FirstOrDefault(w => w.Id == ws.Id) ?? ws);
    }

    [RelayCommand]
    private async Task SwitchWorkspaceAsync(WorkspaceEntity? workspace)
    {
        if (workspace is null || workspace.Id == ActiveWorkspace?.Id) return;

        IsSplitScreen = false;
        SplitSecondaryTab = null;
        FocusedSplitPane = 0;
        ActiveWorkspace = workspace;
        await RefreshTabGroupsAsync();
        SyncTabsOrder();

        var firstInWorkspace = Tabs.FirstOrDefault();
        if (firstInWorkspace is null)
        {
            await CreateAndActivateTabAsync(initialUri: null);
        }
        else
        {
            await ActivateTabAsync(firstInWorkspace);
        }
    }

    [RelayCommand]
    private async Task CreateTabGroupAsync()
    {
        if (IsPrivateMode || string.IsNullOrWhiteSpace(NewTabGroupTitle)) return;
        var group = await _workspaceService.CreateTabGroupAsync(ActiveWorkspaceId, NewTabGroupTitle);
        NewTabGroupTitle = string.Empty;
        await RefreshTabGroupsAsync();
        if (ActiveTab is not null)
        {
            AssignTabToGroup(ActiveTab, group);
        }
    }

    public void AssignTabToGroup(TabViewModel tab, TabGroupEntity? group)
    {
        tab.Model.TabGroupId = group?.Id;
        tab.TabGroupId = group?.Id;
        tab.TabGroupColorHex = group?.ColorHex ?? "Transparent";
        ScheduleSessionSave();
    }

    [RelayCommand]
    private async Task ClearBrowsingDataAsync()
    {
        if (IsPrivateMode) return;
        var options = _dialogService.PromptClearBrowsingData();
        if (options is null) return;

        await _clearBrowsingDataService.ClearAsync(ActiveProfileId, options);
        if (options.ClearSiteStorageAndCache && ActiveTab is not null)
        {
            await ActiveTab.Engine.ClearBrowsingDataAsync();
        }

        if (options.ClearHistory) HistoryEntries.Clear();
        if (options.ClearDownloadsHistory) Downloads.Clear();
        if (options.ClearSitePermissions) Permissions.Clear();
        StatusText = "Browsing data cleared";
    }

    [RelayCommand]
    private async Task ToggleProfilesPanelAsync()
    {
        ActiveDrawer = ActiveDrawer == SideDrawerKind.Profiles ? SideDrawerKind.None : SideDrawerKind.Profiles;
        if (IsProfilesDrawerVisible)
        {
            await RefreshProfilesListAsync();
        }
    }

    [RelayCommand]
    private async Task SwitchProfileAsync(ProfileEntity? targetProfile)
    {
        if (targetProfile is null || targetProfile.Id == ActiveProfileId)
        {
            ActiveDrawer = SideDrawerKind.None;
            return;
        }

        _snapshotDebounceCts?.Cancel();
        await _sessionSnapshotService.SaveSnapshotAsync(
            ActiveProfileId,
            ActiveWorkspaceId,
            BuildSnapshots(),
            windowBounds: null,
            isCleanExit: true);

        foreach (var tab in _allTabs.ToList())
        {
            _tabManager.CloseTab(tab.Id);
            UnhookTab(tab);
            await tab.DisposeAsync();
        }

        _allTabs.Clear();
        Tabs.Clear();
        Bookmarks.Clear();
        HistoryEntries.Clear();
        Downloads.Clear();
        Permissions.Clear();
        Workspaces.Clear();
        TabGroups.Clear();
        IsSplitScreen = false;
        SplitSecondaryTab = null;

        ActiveProfile = targetProfile;
        _profileService.EnsureProfileFolderHealthy(targetProfile);

        await LoadProfilePreferencesAndWorkspacesAsync(CancellationToken.None);
        await LoadExistingDownloadsAsync(CancellationToken.None);
        ActiveDrawer = SideDrawerKind.None;

        await CreateAndActivateTabAsync(initialUri: null);
    }

    [RelayCommand]
    private void OpenManageProfiles()
    {
        _windowService.OpenManageProfilesDialog(async () =>
        {
            await RefreshProfilesListAsync();
            if (Profiles.All(p => p.Id != ActiveProfileId))
            {
                var fallback = Profiles.FirstOrDefault();
                if (fallback is not null)
                {
                    await SwitchProfileAsync(fallback);
                }
            }
            else
            {
                ActiveProfile = Profiles.First(p => p.Id == ActiveProfileId);
            }
        });
    }

    [RelayCommand]
    private async Task NavigateAsync()
    {
        if (ActiveTab is null || string.IsNullOrWhiteSpace(AddressText))
        {
            return;
        }

        var template = SelectedSearchEngine?.UrlTemplate ?? "https://duckduckgo.com/?q={searchTerms}";
        var targetUri = SecureUriValidator.NormalizeAddressInput(AddressText, template);
        if (!_uriValidator.IsAllowedNavigationUri(targetUri))
        {
            StatusText = $"Blocked unsupported scheme: {targetUri.Scheme}";
            return;
        }

        await ActiveTab.NavigateToUriAsync(targetUri);
        ScheduleSessionSave();
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void GoBack() => ActiveTab?.GoBack();

    [RelayCommand(CanExecute = nameof(CanGoForward))]
    private void GoForward() => ActiveTab?.GoForward();

    [RelayCommand]
    private void ReloadOrStop() => ActiveTab?.ReloadOrStop();

    [RelayCommand]
    private async Task HomeAsync()
    {
        if (ActiveTab is not null)
        {
            if (!IsPrivateMode &&
                !string.IsNullOrWhiteSpace(HomepageUrl) &&
                !HomepageUrl.Equals("about:blank", StringComparison.OrdinalIgnoreCase) &&
                !HomepageUrl.Equals(BrowserHomepageConstants.DefaultHomepageUrl, StringComparison.OrdinalIgnoreCase) &&
                Uri.TryCreate(HomepageUrl, UriKind.Absolute, out var customHome) &&
                _uriValidator.IsAllowedNavigationUri(customHome))
            {
                await ActiveTab.NavigateToUriAsync(customHome);
            }
            else
            {
                await ActiveTab.LoadStartPageAsync();
            }

            await RefreshCurrentBookmarkStateAsync();
            ScheduleSessionSave();
        }
    }

    [RelayCommand]
    private async Task ToggleBookmarkAsync()
    {
        var uri = ActiveTab?.Model.Uri;
        if (uri is null || !_uriValidator.IsAllowedNavigationUri(uri) || uri.Scheme.Equals("about", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (IsCurrentPageBookmarked)
        {
            await _bookmarkService.RemoveByUrlAsync(ActiveProfileId, uri.AbsoluteUri);
            IsCurrentPageBookmarked = false;
            StatusText = "Bookmark removed";
        }
        else
        {
            await _bookmarkService.AddBookmarkAsync(ActiveProfileId, ActiveTab!.Title, uri.AbsoluteUri);
            IsCurrentPageBookmarked = true;
            StatusText = "Bookmarked";
        }

        if (IsBookmarksDrawerVisible)
        {
            await RefreshBookmarksAsync();
        }
    }

    [RelayCommand]
    private async Task ToggleBookmarksPanelAsync()
    {
        ActiveDrawer = ActiveDrawer == SideDrawerKind.Bookmarks ? SideDrawerKind.None : SideDrawerKind.Bookmarks;
        if (IsBookmarksDrawerVisible)
        {
            await RefreshBookmarksAsync();
        }
    }

    [RelayCommand]
    private async Task OpenBookmarkAsync(BookmarkEntity? bookmark)
    {
        if (bookmark is null || !Uri.TryCreate(bookmark.Url, UriKind.Absolute, out var uri))
        {
            return;
        }

        if (ActiveTab is not null)
        {
            await ActiveTab.NavigateToUriAsync(uri);
        }
    }

    [RelayCommand]
    private async Task DeleteBookmarkAsync(BookmarkEntity? bookmark)
    {
        if (bookmark is null) return;
        await _bookmarkService.DeleteBookmarkAsync(bookmark.Id);
        await RefreshBookmarksAsync();
        await RefreshCurrentBookmarkStateAsync();
    }

    [RelayCommand]
    private async Task ExportBookmarksAsync()
    {
        var path = _dialogService.ShowSaveHtmlDialog("lightbringer-bookmarks.html");
        if (string.IsNullOrWhiteSpace(path)) return;

        var html = await _bookmarkService.ExportNetscapeHtmlAsync(ActiveProfileId);
        await File.WriteAllTextAsync(path, html);
        StatusText = "Bookmarks exported";
    }

    [RelayCommand]
    private async Task ImportBookmarksAsync()
    {
        var path = _dialogService.ShowOpenHtmlDialog();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;

        var html = await File.ReadAllTextAsync(path);
        var count = await _bookmarkService.ImportNetscapeHtmlAsync(ActiveProfileId, html);
        await RefreshBookmarksAsync();
        StatusText = $"Imported {count} bookmarks";
    }

    [RelayCommand]
    private async Task ToggleHistoryPanelAsync()
    {
        ActiveDrawer = ActiveDrawer == SideDrawerKind.History ? SideDrawerKind.None : SideDrawerKind.History;
        if (IsHistoryDrawerVisible)
        {
            await RefreshHistoryAsync();
        }
    }

    [RelayCommand]
    private async Task OpenHistoryEntryAsync(HistoryEntryEntity? entry)
    {
        if (entry is null || !Uri.TryCreate(entry.Url, UriKind.Absolute, out var uri))
        {
            return;
        }

        if (ActiveTab is not null)
        {
            await ActiveTab.NavigateToUriAsync(uri);
        }
    }

    [RelayCommand]
    private async Task DeleteHistoryEntryAsync(HistoryEntryEntity? entry)
    {
        if (entry is null) return;
        await _historyService.DeleteEntryAsync(entry.Id);
        await RefreshHistoryAsync();
    }

    [RelayCommand]
    private async Task ClearHistoryAsync()
    {
        await _historyService.ClearAllAsync(ActiveProfileId);
        await RefreshHistoryAsync();
        StatusText = "History cleared";
    }

    [RelayCommand]
    private void ToggleDownloadsPanel()
    {
        ActiveDrawer = ActiveDrawer == SideDrawerKind.Downloads ? SideDrawerKind.None : SideDrawerKind.Downloads;
    }

    [RelayCommand]
    private void CloseDrawer() => ActiveDrawer = SideDrawerKind.None;

    [RelayCommand]
    private void ToggleFindBar()
    {
        IsFindBarOpen = !IsFindBarOpen;
        if (!IsFindBarOpen)
        {
            FindStatusText = string.Empty;
        }
    }

    [RelayCommand]
    private void CloseFindBar()
    {
        IsFindBarOpen = false;
        FindStatusText = string.Empty;
    }

    [RelayCommand]
    private async Task FindNextAsync()
    {
        if (ActiveTab is null || string.IsNullOrEmpty(FindQuery)) return;
        var found = await ActiveTab.FindInPageAsync(FindQuery, forward: true);
        FindStatusText = found > 0 ? "Match found" : "No matches";
    }

    [RelayCommand]
    private async Task FindPreviousAsync()
    {
        if (ActiveTab is null || string.IsNullOrEmpty(FindQuery)) return;
        var found = await ActiveTab.FindInPageAsync(FindQuery, forward: false);
        FindStatusText = found > 0 ? "Match found" : "No matches";
    }

    [RelayCommand]
    private void ZoomIn()
    {
        ActiveTab?.ZoomIn();
        UpdateZoomDisplay();
    }

    [RelayCommand]
    private void ZoomOut()
    {
        ActiveTab?.ZoomOut();
        UpdateZoomDisplay();
    }

    [RelayCommand]
    private void ResetZoom()
    {
        ActiveTab?.ResetZoom();
        UpdateZoomDisplay();
    }

    [RelayCommand]
    private async Task PrintAsync()
    {
        if (ActiveTab is not null)
        {
            await ActiveTab.PrintAsync();
        }
    }

    public async Task SaveAndDisposeOnCloseAsync(string? windowBounds = null)
    {
        _isClosing = true;
        _snapshotDebounceCts?.Cancel();
        _snapshotDebounceCts?.Dispose();
        _suspensionTimerCts?.Cancel();
        _suspensionTimerCts?.Dispose();

        if (!IsPrivateMode)
        {
            var snapshots = BuildSnapshots();
            await _sessionSnapshotService.SaveSnapshotAsync(
                ActiveProfileId,
                ActiveWorkspaceId,
                snapshots,
                windowBounds,
                isCleanExit: true);
        }

        foreach (var tab in _allTabs.ToList())
        {
            UnhookTab(tab);
            await tab.DisposeAsync();
        }

        _allTabs.Clear();
        Tabs.Clear();

        if (IsPrivateMode && !string.IsNullOrWhiteSpace(PrivateTempFolder) && Directory.Exists(PrivateTempFolder))
        {
            try
            {
                Directory.Delete(PrivateTempFolder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Best-effort cleanup; PrivateTempSweeper sweeps any remaining folders on next startup.
            }
        }
    }

    private async Task<TabViewModel> CreateAndActivateTabAsync(Uri? initialUri, CancellationToken ct = default)
    {
        var model = _tabManager.CreateTab(initialUri, activate: true);
        model.WorkspaceId = ActiveWorkspaceId;
        var vm = CreateTabViewModel(model);
        SyncTabsOrder();
        await ActivateTabAsync(vm, ct);
        ScheduleSessionSave();
        return vm;
    }

    private TabViewModel CreateTabViewModel(BrowserTabModel model)
    {
        var engine = _engineFactory();
        var vm = new TabViewModel(model, engine, _uriValidator, _paths, ActiveProfileId, IsPrivateMode, PrivateTempFolder);
        vm.OpenNewTabRequested += OnTabOpenNewTabRequested;
        vm.DownloadRequested += OnTabDownloadRequested;
        vm.PermissionRequested += OnTabPermissionRequested;
        vm.PageLoaded += OnTabPageLoaded;
        vm.TabStateChanged += OnTabStateChanged;
        _allTabs.Add(vm);
        if (vm.WorkspaceId == ActiveWorkspaceId)
        {
            Tabs.Add(vm);
        }
        return vm;
    }

    private void UnhookTab(TabViewModel tab)
    {
        tab.OpenNewTabRequested -= OnTabOpenNewTabRequested;
        tab.DownloadRequested -= OnTabDownloadRequested;
        tab.PermissionRequested -= OnTabPermissionRequested;
        tab.PageLoaded -= OnTabPageLoaded;
        tab.TabStateChanged -= OnTabStateChanged;
        if (ActiveTab == tab)
        {
            tab.PropertyChanged -= OnActiveTabPropertyChanged;
        }
    }

    private async Task ActivateTabAsync(TabViewModel tab, CancellationToken ct = default)
    {
        if (ActiveTab is not null)
        {
            ActiveTab.IsActive = false;
            ActiveTab.PropertyChanged -= OnActiveTabPropertyChanged;
        }

        ActiveTab = tab;
        tab.IsActive = true;
        tab.PropertyChanged += OnActiveTabPropertyChanged;
        SyncFromActiveTab();

        await tab.EnsureInitializedAsync(ct);
        await RefreshCurrentBookmarkStateAsync();
    }

    private void SyncTabsOrder()
    {
        Tabs.Clear();
        foreach (var model in _tabManager.Tabs)
        {
            var vm = _allTabs.FirstOrDefault(t => t.Id == model.Id);
            if (vm is not null && vm.WorkspaceId == ActiveWorkspaceId)
            {
                Tabs.Add(vm);
            }
        }
    }

    private void SyncFromActiveTab()
    {
        if (ActiveTab is null)
        {
            WindowTitle = "Lightbringer Browser";
            AddressText = string.Empty;
            StatusText = "Ready";
            IsLoading = false;
            CanGoBack = false;
            CanGoForward = false;
            ZoomPercentText = "100%";
            return;
        }

        var suffix = IsPrivateMode ? " — Lightbringer Private" : " — Lightbringer Browser";
        WindowTitle = string.IsNullOrWhiteSpace(ActiveTab.Title) || ActiveTab.Title is "New Tab" or "Private Tab"
            ? (IsPrivateMode ? "Lightbringer Private" : "Lightbringer Browser")
            : $"{ActiveTab.Title}{suffix}";
        AddressText = ActiveTab.AddressText;
        StatusText = ActiveTab.StatusText;
        IsLoading = ActiveTab.IsLoading;
        CanGoBack = ActiveTab.CanGoBack;
        CanGoForward = ActiveTab.CanGoForward;
        UpdateZoomDisplay();
    }

    private void UpdateZoomDisplay()
    {
        var factor = ActiveTab?.ZoomFactor ?? 1.0;
        ZoomPercentText = $"{Math.Round(factor * 100):0}%";
    }

    private void OnActiveTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        SyncFromActiveTab();
        if (e.PropertyName == nameof(TabViewModel.AddressText))
        {
            _ = RefreshCurrentBookmarkStateAsync();
        }
    }

    private async void OnTabOpenNewTabRequested(object? sender, Uri uri)
    {
        await CreateAndActivateTabAsync(uri);
    }

    private async void OnTabPageLoaded(object? sender, Uri uri)
    {
        if (sender is TabViewModel tab)
        {
            if (!BrowserHomepageConstants.IsInternalHomepageUri(uri))
            {
                await _historyService.RecordVisitAsync(ActiveProfileId, uri, tab.Title, isPrivate: IsPrivateMode);
            }

            if (tab == ActiveTab)
            {
                await RefreshCurrentBookmarkStateAsync();
            }

            if (IsHistoryDrawerVisible && !IsPrivateMode)
            {
                await RefreshHistoryAsync();
            }
        }
    }

    private async void OnTabPermissionRequested(object? sender, PermissionRequestEventArgs e)
    {
        var origin = OriginHelper.NormalizeOrigin(e.Origin);
        if (!IsPrivateMode)
        {
            var saved = await _permissionService.GetDecisionAsync(ActiveProfileId, origin, e.PermissionKind);
            if (saved is PermissionDecision.Allow or PermissionDecision.Deny)
            {
                e.Decision = saved.Value;
                return;
            }
        }

        var prompt = _dialogService.PromptPermission(origin, e.PermissionKind);
        e.Decision = prompt.Decision;

        if (prompt.Remember && !IsPrivateMode)
        {
            await _permissionService.SetDecisionAsync(ActiveProfileId, origin, e.PermissionKind, prompt.Decision, isPrivate: false);
            if (IsPermissionsDrawerVisible)
            {
                await RefreshPermissionsAsync();
            }
        }
    }

    private async void OnTabDownloadRequested(object? sender, DownloadRequestEventArgs e)
    {
        if (DangerousFileClassifier.IsDangerousExtension(e.SuggestedFileName))
        {
            var confirmed = _dialogService.ConfirmDangerousDownload(e.SuggestedFileName, e.Uri);
            if (!confirmed)
            {
                e.Cancel = true;
                StatusText = $"Blocked dangerous download: {e.SuggestedFileName}";
                return;
            }
        }

        e.Handled = true;
        var targetPath = e.TargetPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads",
            e.SuggestedFileName);
        e.TargetPath = targetPath;

        var entity = await _downloadManager.RegisterDownloadAsync(
            ActiveProfileId,
            e.Uri,
            targetPath,
            e.TotalBytes,
            isPrivate: IsPrivateMode);

        var itemVm = new DownloadItemViewModel(entity, _downloadManager, e.Handle, isPrivate: IsPrivateMode);
        Downloads.Insert(0, itemVm);
        ActiveDrawer = SideDrawerKind.Downloads;
    }

    private void OnTabStateChanged(object? sender, EventArgs e) => ScheduleSessionSave();

    private async Task RefreshCurrentBookmarkStateAsync()
    {
        var url = ActiveTab?.Model.Uri?.AbsoluteUri;
        IsCurrentPageBookmarked = !string.IsNullOrWhiteSpace(url) &&
                                  await _bookmarkService.IsBookmarkedAsync(ActiveProfileId, url);
    }

    private async Task RefreshBookmarksAsync()
    {
        var items = await _bookmarkService.SearchBookmarksAsync(ActiveProfileId, BookmarkSearchQuery);
        Bookmarks.Clear();
        foreach (var item in items)
        {
            Bookmarks.Add(item);
        }
    }

    private async Task RefreshHistoryAsync()
    {
        var items = await _historyService.SearchHistoryAsync(ActiveProfileId, HistorySearchQuery);
        HistoryEntries.Clear();
        foreach (var item in items)
        {
            HistoryEntries.Add(item);
        }
    }

    private async Task LoadExistingDownloadsAsync(CancellationToken ct)
    {
        var existing = await _downloadManager.GetDownloadsAsync(ActiveProfileId, ct);
        Downloads.Clear();
        foreach (var item in existing)
        {
            Downloads.Add(new DownloadItemViewModel(item, _downloadManager, handle: null, isPrivate: false));
        }
    }

    private async Task RefreshProfilesListAsync(CancellationToken ct = default)
    {
        var list = await _profileService.GetProfilesAsync(ct);
        Profiles.Clear();
        foreach (var p in list)
        {
            Profiles.Add(p);
        }
    }

    private async Task RefreshPermissionsAsync(CancellationToken ct = default)
    {
        var list = await _permissionService.GetPermissionsAsync(ActiveProfileId, ct);
        Permissions.Clear();
        foreach (var p in list)
        {
            Permissions.Add(p);
        }
    }

    private async Task LoadProfilePreferencesAndWorkspacesAsync(CancellationToken ct)
    {
        var defaultWs = await _workspaceService.EnsureDefaultWorkspaceAsync(ActiveProfileId, ct);
        await RefreshWorkspacesAsync(ct);
        ActiveWorkspace = Workspaces.FirstOrDefault(w => w.Id == defaultWs.Id) ?? defaultWs;
        await RefreshTabGroupsAsync(ct);

        SelectedThemeMode = await _themePreferenceService.GetThemeModeAsync(ActiveProfileId, ct);
        _themeApplier.ApplyTheme(SelectedThemeMode);
        SelectedTabLayout = await _themePreferenceService.GetTabLayoutAsync(ActiveProfileId, ct);
        HomepageUrl = await _themePreferenceService.GetHomepageAsync(ActiveProfileId, ct);

        var activePreset = await _searchEngineService.GetActiveSearchEngineAsync(ActiveProfileId, ct);
        SelectedSearchEngine = SearchEnginePresets.FirstOrDefault(p => p.Id == activePreset.Id) ?? activePreset;
    }

    private async Task RefreshWorkspacesAsync(CancellationToken ct = default)
    {
        var list = await _workspaceService.GetWorkspacesAsync(ActiveProfileId, includeArchived: false, ct);
        Workspaces.Clear();
        foreach (var w in list)
        {
            Workspaces.Add(w);
        }
    }

    private async Task RefreshTabGroupsAsync(CancellationToken ct = default)
    {
        var list = await _workspaceService.GetTabGroupsAsync(ActiveWorkspaceId, ct);
        TabGroups.Clear();
        foreach (var g in list)
        {
            TabGroups.Add(g);
        }
    }

    private void StartIdleSuspensionLoop()
    {
        _suspensionTimerCts?.Cancel();
        _suspensionTimerCts?.Dispose();
        var cts = new CancellationTokenSource();
        _suspensionTimerCts = cts;

        _ = Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
            try
            {
                while (await timer.WaitForNextTickAsync(cts.Token).ConfigureAwait(false))
                {
                    if (!_entitlementService.IsFeatureEnabled("perf.idle_tab_suspension"))
                    {
                        continue;
                    }

                    var now = DateTimeOffset.UtcNow;
                    var candidates = _allTabs.Where(t => IdleTabSuspensionPolicy.IsEligibleForSuspension(
                        new TabSuspensionCandidate(
                            t.Id,
                            t.IsInitialized,
                            t.IsSuspended,
                            t.IsActive,
                            t == SplitSecondaryTab,
                            t.IsPinned,
                            t.IsPlayingAudio,
                            t.LastActivatedUtc),
                        now)).ToList();

                    if (candidates.Count > 0 && System.Windows.Application.Current?.Dispatcher is { } dispatcher)
                    {
                        await dispatcher.InvokeAsync(async () =>
                        {
                            foreach (var tab in candidates)
                            {
                                await tab.TrySuspendIfIdleAsync();
                            }
                        });
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
        }, cts.Token);
    }

    private void ScheduleSessionSave()
    {
        if (_isClosing || IsPrivateMode || _pendingRecovery is not null) return;

        _snapshotDebounceCts?.Cancel();
        _snapshotDebounceCts?.Dispose();
        var cts = new CancellationTokenSource();
        _snapshotDebounceCts = cts;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromMilliseconds(1500), cts.Token).ConfigureAwait(false);
                var snapshots = BuildSnapshots();
                await _sessionSnapshotService.SaveSnapshotAsync(
                    ActiveProfileId,
                    ActiveWorkspaceId,
                    snapshots,
                    windowBounds: null,
                    isCleanExit: false,
                    cts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }, cts.Token);
    }

    private IReadOnlyList<SessionTabSnapshot> BuildSnapshots()
    {
        var list = new List<SessionTabSnapshot>(_allTabs.Count);
        for (var i = 0; i < _allTabs.Count; i++)
        {
            var tab = _allTabs[i];
            var url = tab.Model.Uri?.AbsoluteUri ?? "about:blank";
            list.Add(new SessionTabSnapshot(tab.Id, url, tab.Title, i, tab.IsPinned, tab.IsActive, tab.TabGroupId, tab.WorkspaceId));
        }

        return list;
    }
}
