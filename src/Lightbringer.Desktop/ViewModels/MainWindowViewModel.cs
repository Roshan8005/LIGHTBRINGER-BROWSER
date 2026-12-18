using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lightbringer.Application.Tabs;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Services;
using Lightbringer.Desktop.Services;

namespace Lightbringer.Desktop.ViewModels;

/// <summary>
/// Coordinates tabs, keyboard shortcuts, multi-window creation, and debounced session snapshots.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly ITabManager _tabManager;
    private readonly Func<IBrowserEngine> _engineFactory;
    private readonly ISecureUriValidator _uriValidator;
    private readonly IBrowserPaths _paths;
    private readonly ISessionSnapshotService _sessionSnapshotService;
    private readonly IWindowService _windowService;
    private CancellationTokenSource? _snapshotDebounceCts;
    private bool _isInitialized;
    private bool _isClosing;

    public MainWindowViewModel(
        ITabManager tabManager,
        Func<IBrowserEngine> engineFactory,
        ISecureUriValidator uriValidator,
        IBrowserPaths paths,
        ISessionSnapshotService sessionSnapshotService,
        IWindowService windowService)
    {
        _tabManager = tabManager;
        _engineFactory = engineFactory;
        _uriValidator = uriValidator;
        _paths = paths;
        _sessionSnapshotService = sessionSnapshotService;
        _windowService = windowService;
    }

    public ObservableCollection<TabViewModel> Tabs { get; } = new();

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

    public string ReloadOrStopGlyph => IsLoading ? "✕" : "↻";
    public string ReloadOrStopTooltip => IsLoading ? "Stop loading (Esc)" : "Reload page (Ctrl+R)";

    public async Task InitializeAsync(Uri? initialUri = null, CancellationToken ct = default)
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;
        await CreateAndActivateTabAsync(initialUri, ct);
    }

    [RelayCommand]
    private async Task NewTabAsync()
    {
        await CreateAndActivateTabAsync(initialUri: null);
    }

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
        Tabs.Remove(target);
        await target.DisposeAsync();

        if (result.NextActiveTab is null)
        {
            await CreateAndActivateTabAsync(initialUri: null);
            return;
        }

        var nextVm = Tabs.FirstOrDefault(t => t.Id == result.NextActiveTab.Id);
        if (nextVm is not null)
        {
            await ActivateTabAsync(nextVm);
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
        if (next is null)
        {
            return;
        }

        var vm = Tabs.FirstOrDefault(t => t.Id == next.Id);
        if (vm is not null)
        {
            await ActivateTabAsync(vm);
        }
    }

    [RelayCommand]
    private async Task PreviousTabAsync()
    {
        var prev = _tabManager.SelectPreviousTab();
        if (prev is null)
        {
            return;
        }

        var vm = Tabs.FirstOrDefault(t => t.Id == prev.Id);
        if (vm is not null)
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
    private void ToggleMuteTab(TabViewModel? tab)
    {
        var target = tab ?? ActiveTab;
        target?.ToggleMute();
    }

    [RelayCommand]
    private void MoveTabLeft(TabViewModel? tab)
    {
        var target = tab ?? ActiveTab;
        if (target is null)
        {
            return;
        }

        var index = Tabs.IndexOf(target);
        if (index > 0)
        {
            MoveTab(index, index - 1);
        }
    }

    [RelayCommand]
    private void MoveTabRight(TabViewModel? tab)
    {
        var target = tab ?? ActiveTab;
        if (target is null)
        {
            return;
        }

        var index = Tabs.IndexOf(target);
        if (index >= 0 && index < Tabs.Count - 1)
        {
            MoveTab(index, index + 1);
        }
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
    private void NewWindow()
    {
        _windowService.OpenNewWindow();
    }

    [RelayCommand]
    private async Task NavigateAsync()
    {
        if (ActiveTab is null || string.IsNullOrWhiteSpace(AddressText))
        {
            return;
        }

        await ActiveTab.NavigateToInputAsync(AddressText);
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
            await ActiveTab.LoadStartPageAsync();
            ScheduleSessionSave();
        }
    }

    public async Task SaveAndDisposeOnCloseAsync(string? windowBounds = null)
    {
        _isClosing = true;
        _snapshotDebounceCts?.Cancel();
        _snapshotDebounceCts?.Dispose();

        var snapshots = BuildSnapshots();
        await _sessionSnapshotService.SaveSnapshotAsync(
            "default",
            "default-ws",
            snapshots,
            windowBounds,
            isCleanExit: true);

        foreach (var tab in Tabs.ToList())
        {
            UnhookTab(tab);
            await tab.DisposeAsync();
        }

        Tabs.Clear();
    }

    private async Task<TabViewModel> CreateAndActivateTabAsync(Uri? initialUri, CancellationToken ct = default)
    {
        var model = _tabManager.CreateTab(initialUri, activate: true);
        var vm = CreateTabViewModel(model);
        SyncTabsOrder();
        await ActivateTabAsync(vm, ct);
        ScheduleSessionSave();
        return vm;
    }

    private TabViewModel CreateTabViewModel(BrowserTabModel model)
    {
        var engine = _engineFactory();
        var vm = new TabViewModel(model, engine, _uriValidator, _paths);
        vm.OpenNewTabRequested += OnTabOpenNewTabRequested;
        vm.TabStateChanged += OnTabStateChanged;
        Tabs.Add(vm);
        return vm;
    }

    private void UnhookTab(TabViewModel tab)
    {
        tab.OpenNewTabRequested -= OnTabOpenNewTabRequested;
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
    }

    private void SyncTabsOrder()
    {
        for (var targetIdx = 0; targetIdx < _tabManager.Tabs.Count; targetIdx++)
        {
            var id = _tabManager.Tabs[targetIdx].Id;
            var currentIdx = -1;
            for (var i = 0; i < Tabs.Count; i++)
            {
                if (Tabs[i].Id == id)
                {
                    currentIdx = i;
                    break;
                }
            }

            if (currentIdx >= 0 && currentIdx != targetIdx)
            {
                Tabs.Move(currentIdx, targetIdx);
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
            return;
        }

        WindowTitle = string.IsNullOrWhiteSpace(ActiveTab.Title) || ActiveTab.Title == "New Tab"
            ? "Lightbringer Browser"
            : $"{ActiveTab.Title} — Lightbringer Browser";
        AddressText = ActiveTab.AddressText;
        StatusText = ActiveTab.StatusText;
        IsLoading = ActiveTab.IsLoading;
        CanGoBack = ActiveTab.CanGoBack;
        CanGoForward = ActiveTab.CanGoForward;
    }

    private void OnActiveTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        SyncFromActiveTab();
    }

    private async void OnTabOpenNewTabRequested(object? sender, Uri uri)
    {
        await CreateAndActivateTabAsync(uri);
    }

    private void OnTabStateChanged(object? sender, EventArgs e)
    {
        ScheduleSessionSave();
    }

    private void ScheduleSessionSave()
    {
        if (_isClosing)
        {
            return;
        }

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
                    "default",
                    "default-ws",
                    snapshots,
                    windowBounds: null,
                    isCleanExit: false,
                    cts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Debounced by a newer change.
            }
        }, cts.Token);
    }

    private IReadOnlyList<SessionTabSnapshot> BuildSnapshots()
    {
        var list = new List<SessionTabSnapshot>(Tabs.Count);
        for (var i = 0; i < Tabs.Count; i++)
        {
            var tab = Tabs[i];
            var url = tab.Model.Uri?.AbsoluteUri ?? "about:blank";
            list.Add(new SessionTabSnapshot(
                tab.Id,
                url,
                tab.Title,
                i,
                tab.IsPinned,
                tab.IsActive));
        }

        return list;
    }
}
