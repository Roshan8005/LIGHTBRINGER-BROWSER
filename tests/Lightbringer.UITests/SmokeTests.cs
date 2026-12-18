using Lightbringer.Application.Services;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Services;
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
        public int StopCount { get; private set; }

        public Uri? CurrentUri { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public bool IsLoading { get; private set; }
        public bool CanGoBack { get; set; }
        public bool CanGoForward { get; set; }
        public bool IsMuted { get; set; }
        public double ZoomFactor { get; set; } = 1.0;

        public event EventHandler<NavigationEventArgs>? NavigationStarting;
        public event EventHandler<NavigationCompletedEventArgs>? NavigationCompleted;
        public event EventHandler<NewWindowRequestEventArgs>? NewWindowRequested { add { } remove { } }
        public event EventHandler<PermissionRequestEventArgs>? PermissionRequested { add { } remove { } }
        public event EventHandler<DownloadRequestEventArgs>? DownloadStarting { add { } remove { } }
        public event EventHandler<string>? TitleChanged;
        public event EventHandler<bool>? AudioStateChanged { add { } remove { } }
        public event EventHandler<string?>? StatusTextChanged;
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
        public void Stop() => StopCount++;
        public Task<string?> ExecuteScriptAsync(string script) => Task.FromResult<string?>(null);
        public Task<bool> TrySuspendAsync() => Task.FromResult(false);
        public Task ResumeAsync() => Task.CompletedTask;
        public Task<int> FindInPageAsync(string query, bool forward = true) => Task.FromResult(0);
        public Task PrintAsync() => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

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

        public void RaiseStatusTextChanged(string? status)
        {
            StatusTextChanged?.Invoke(this, status);
        }
    }

    [Fact]
    public async Task InitializeAsync_ConfiguresEngineWithHostObjectsDisabledAndLoadsStartPage()
    {
        var engine = new TestBrowserEngine();
        var vm = new MainWindowViewModel(engine, new SecureUriValidator(), new BrowserPaths());

        await vm.InitializeAsync();

        Assert.NotNull(engine.InitializedOptions);
        Assert.False(engine.InitializedOptions!.AreHostObjectsAllowed);
        Assert.False(engine.InitializedOptions.IsPrivate);
        Assert.NotNull(engine.LastHtml);
        Assert.Contains("LIGHTBRINGER BROWSER", engine.LastHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NavigateAndComplete_UpdatesAddressTitleAndLoadingState()
    {
        var engine = new TestBrowserEngine();
        var vm = new MainWindowViewModel(engine, new SecureUriValidator(), new BrowserPaths());
        await vm.InitializeAsync();
        engine.RaiseNavigationCompleted(new Uri("about:blank"), true);

        vm.AddressText = "example.com";
        await vm.NavigateCommand.ExecuteAsync(null);

        Assert.Equal("https://example.com/", engine.LastNavigatedUri?.AbsoluteUri);

        var navArgs = engine.RaiseNavigationStarting(new Uri("https://example.com/"));
        Assert.False(navArgs.Cancel);
        Assert.True(vm.IsLoading);
        Assert.Equal("✕", vm.ReloadOrStopGlyph);

        engine.CanGoBack = true;
        engine.RaiseSourceChanged(new Uri("https://example.com/"));
        engine.RaiseTitleChanged("Example Domain");
        engine.RaiseNavigationCompleted(new Uri("https://example.com/"), true);

        Assert.False(vm.IsLoading);
        Assert.Equal("↻", vm.ReloadOrStopGlyph);
        Assert.True(vm.CanGoBack);
        Assert.Equal("Example Domain — Lightbringer Browser", vm.WindowTitle);
        Assert.Equal("Done", vm.StatusText);
    }

    [Fact]
    public async Task NavigationFailure_RendersErrorPageAndPreservesAddressText()
    {
        var engine = new TestBrowserEngine();
        var vm = new MainWindowViewModel(engine, new SecureUriValidator(), new BrowserPaths());
        await vm.InitializeAsync();
        engine.RaiseNavigationCompleted(new Uri("about:blank"), true);

        vm.AddressText = "https://nonexistent.invalid/";
        await vm.NavigateCommand.ExecuteAsync(null);
        engine.RaiseNavigationStarting(new Uri("https://nonexistent.invalid/"));
        engine.RaiseNavigationCompleted(new Uri("https://nonexistent.invalid/"), false, "HostNameNotResolved");

        Assert.False(vm.IsLoading);
        Assert.Equal("https://nonexistent.invalid/", vm.AddressText);
        Assert.Contains("Site cannot be reached", engine.LastHtml, StringComparison.Ordinal);
        Assert.Contains("HostNameNotResolved", vm.StatusText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NavigationStarting_CancelsDisallowedScheme()
    {
        var engine = new TestBrowserEngine();
        var vm = new MainWindowViewModel(engine, new SecureUriValidator(), new BrowserPaths());
        await vm.InitializeAsync();
        engine.RaiseNavigationCompleted(new Uri("about:blank"), true);

        var args = engine.RaiseNavigationStarting(new Uri("file:///C:/Windows/System32/cmd.exe"));
        Assert.True(args.Cancel);
    }
}
