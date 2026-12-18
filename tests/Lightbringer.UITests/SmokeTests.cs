using Lightbringer.Application.Services;
using Lightbringer.Application.Tabs;
using Lightbringer.Core.Engine;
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
        public double ZoomFactor { get; set; } = 1.0;

        public event EventHandler<NavigationEventArgs>? NavigationStarting;
        public event EventHandler<NavigationCompletedEventArgs>? NavigationCompleted;
        public event EventHandler<NewWindowRequestEventArgs>? NewWindowRequested;
        public event EventHandler<PermissionRequestEventArgs>? PermissionRequested { add { } remove { } }
        public event EventHandler<DownloadRequestEventArgs>? DownloadStarting { add { } remove { } }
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
        public Task<int> FindInPageAsync(string query, bool forward = true) => Task.FromResult(0);
        public Task PrintAsync() => Task.CompletedTask;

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
    }

    private sealed class StubSessionSnapshotService : ISessionSnapshotService
    {
        public bool LastIsCleanExit { get; private set; }
        public int SaveCount { get; private set; }

        public Task SaveSnapshotAsync(
            string profileId,
            string workspaceId,
            IReadOnlyList<SessionTabSnapshot> tabs,
            string? windowBounds,
            bool isCleanExit,
            CancellationToken ct = default)
        {
            SaveCount++;
            LastIsCleanExit = isCleanExit;
            return Task.CompletedTask;
        }
    }

    private sealed class StubWindowService : IWindowService
    {
        public int OpenedWindows { get; private set; }
        public void OpenNewWindow(Uri? initialUri = null) => OpenedWindows++;
    }

    private static (MainWindowViewModel Vm, List<TestBrowserEngine> Engines, StubSessionSnapshotService Sessions, StubWindowService Windows) CreateSut()
    {
        var engines = new List<TestBrowserEngine>();
        var sessions = new StubSessionSnapshotService();
        var windows = new StubWindowService();
        var vm = new MainWindowViewModel(
            new TabManager(),
            () =>
            {
                var e = new TestBrowserEngine();
                engines.Add(e);
                return e;
            },
            new SecureUriValidator(),
            new BrowserPaths(),
            sessions,
            windows);
        return (vm, engines, sessions, windows);
    }

    [Fact]
    public async Task InitializeAsync_CreatesFirstTabWithHostObjectsDisabled()
    {
        var (vm, engines, _, _) = CreateSut();
        await vm.InitializeAsync();

        Assert.Single(vm.Tabs);
        Assert.NotNull(vm.ActiveTab);
        Assert.False(engines[0].InitializedOptions!.AreHostObjectsAllowed);
        Assert.Contains("LIGHTBRINGER BROWSER", engines[0].LastHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NavigateAndComplete_UpdatesAddressTitleAndLoadingState()
    {
        var (vm, engines, _, _) = CreateSut();
        await vm.InitializeAsync();
        engines[0].RaiseNavigationCompleted(new Uri("about:blank"), true);

        vm.AddressText = "example.com";
        await vm.NavigateCommand.ExecuteAsync(null);

        Assert.Equal("https://example.com/", engines[0].LastNavigatedUri?.AbsoluteUri);

        var navArgs = engines[0].RaiseNavigationStarting(new Uri("https://example.com/"));
        Assert.False(navArgs.Cancel);
        Assert.True(vm.IsLoading);

        engines[0].CanGoBack = true;
        engines[0].RaiseSourceChanged(new Uri("https://example.com/"));
        engines[0].RaiseTitleChanged("Example Domain");
        engines[0].RaiseNavigationCompleted(new Uri("https://example.com/"), true);

        Assert.False(vm.IsLoading);
        Assert.True(vm.CanGoBack);
        Assert.Equal("Example Domain — Lightbringer Browser", vm.WindowTitle);
        Assert.Equal("Done", vm.StatusText);
    }

    [Fact]
    public async Task MultiTabLifecycle_ClosesActiveTabDisposesEngineAndReopensClosed()
    {
        var (vm, engines, sessions, windows) = CreateSut();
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
        Assert.NotNull(vm.ActiveTab);

        await vm.ReopenClosedTabCommand.ExecuteAsync(null);
        Assert.Equal(11, vm.Tabs.Count);

        vm.NewWindowCommand.Execute(null);
        Assert.Equal(1, windows.OpenedWindows);

        await vm.SaveAndDisposeOnCloseAsync("0,0,1280,800");
        Assert.True(sessions.LastIsCleanExit);
        Assert.All(engines, e => Assert.True(e.IsDisposed));
    }

    [Fact]
    public async Task NewWindowRequested_OpensPopupUriInNewTab()
    {
        var (vm, engines, _, _) = CreateSut();
        await vm.InitializeAsync();

        var args = engines[0].RaiseNewWindowRequested(new Uri("https://popup.example/"));
        Assert.True(args.Handled);
        Assert.Equal(2, vm.Tabs.Count);
        Assert.Equal("https://popup.example/", vm.ActiveTab?.AddressText);
    }
}
