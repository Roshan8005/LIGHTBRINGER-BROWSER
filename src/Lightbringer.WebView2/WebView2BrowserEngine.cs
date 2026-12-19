using System.IO;
using System.Text.Json;
using System.Windows;
using Lightbringer.Core.Engine;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Core;
using WpfWebView2 = Microsoft.Web.WebView2.Wpf.WebView2;

namespace Lightbringer.WebView2;

/// <summary>
/// WebView2 implementation of <see cref="IBrowserEngine"/>.
/// </summary>
public sealed class WebView2BrowserEngine : IBrowserEngine
{
    private readonly ILogger<WebView2BrowserEngine>? _logger;
    private readonly WpfWebView2 _webView;
    private bool _initialized;
    private bool _disposed;

    public WebView2BrowserEngine(ILogger<WebView2BrowserEngine>? logger = null)
    {
        _logger = logger;
        _webView = new WpfWebView2();
    }

    public UIElement VisualControl => _webView;

    public Uri? CurrentUri { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public bool IsLoading { get; private set; }
    public bool CanGoBack => _initialized && _webView.CanGoBack;
    public bool CanGoForward => _initialized && _webView.CanGoForward;

    public bool IsMuted
    {
        get => _initialized && _webView.CoreWebView2.IsMuted;
        set
        {
            if (_initialized)
            {
                _webView.CoreWebView2.IsMuted = value;
            }
        }
    }

    public bool IsPlayingAudio => _initialized && _webView.CoreWebView2.IsDocumentPlayingAudio;

    public double ZoomFactor
    {
        get => _initialized ? _webView.ZoomFactor : 1.0;
        set
        {
            if (_initialized)
            {
                _webView.ZoomFactor = Math.Clamp(value, 0.25, 5.0);
            }
        }
    }

    public event EventHandler<NavigationEventArgs>? NavigationStarting;
    public event EventHandler<NavigationCompletedEventArgs>? NavigationCompleted;
    public event EventHandler<NewWindowRequestEventArgs>? NewWindowRequested;
    public event EventHandler<PermissionRequestEventArgs>? PermissionRequested;
    public event EventHandler<DownloadRequestEventArgs>? DownloadStarting;
    public event EventHandler<string>? TitleChanged;
    public event EventHandler<bool>? AudioStateChanged;
    public event EventHandler<string?>? StatusTextChanged;
    public event EventHandler<Uri?>? SourceChanged;

    public async Task InitializeAsync(BrowserEngineOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_initialized)
        {
            return;
        }

        ct.ThrowIfCancellationRequested();
        Directory.CreateDirectory(options.UserDataFolder);

        var envOptions = new CoreWebView2EnvironmentOptions();
        if (!string.IsNullOrWhiteSpace(options.ProxyUrl))
        {
            envOptions.AdditionalBrowserArguments = $"--proxy-server={options.ProxyUrl}";
        }

        var environment = await CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: options.UserDataFolder,
            options: envOptions);

        await _webView.EnsureCoreWebView2Async(environment);

        var core = _webView.CoreWebView2;
        core.Settings.AreHostObjectsAllowed = false;
        core.Settings.AreDefaultScriptDialogsEnabled = true;
        core.Settings.IsStatusBarEnabled = false;

        if (!string.IsNullOrWhiteSpace(options.VirtualHostName) &&
            !string.IsNullOrWhiteSpace(options.VirtualHostFolderPath) &&
            Directory.Exists(options.VirtualHostFolderPath))
        {
            core.SetVirtualHostNameToFolderMapping(
                options.VirtualHostName,
                options.VirtualHostFolderPath,
                CoreWebView2HostResourceAccessKind.DenyCors);
        }

        if (!string.IsNullOrWhiteSpace(options.HomepageDataHostName) &&
            !string.IsNullOrWhiteSpace(options.HomepageDataFolderPath) &&
            Directory.Exists(options.HomepageDataFolderPath))
        {
            core.SetVirtualHostNameToFolderMapping(
                options.HomepageDataHostName,
                options.HomepageDataFolderPath,
                CoreWebView2HostResourceAccessKind.Allow);
        }

        if (!string.IsNullOrWhiteSpace(options.UserAgent))
        {
            core.Settings.UserAgent = options.UserAgent;
        }

        core.NavigationStarting += OnCoreNavigationStarting;
        core.NavigationCompleted += OnCoreNavigationCompleted;
        core.NewWindowRequested += OnCoreNewWindowRequested;
        core.PermissionRequested += OnCorePermissionRequested;
        core.DownloadStarting += OnCoreDownloadStarting;
        core.DocumentTitleChanged += OnCoreDocumentTitleChanged;
        core.IsMutedChanged += OnCoreIsMutedChanged;
        core.IsDocumentPlayingAudioChanged += OnCoreIsMutedChanged;
        core.StatusBarTextChanged += OnCoreStatusBarTextChanged;
        core.SourceChanged += OnCoreSourceChanged;

        _initialized = true;
        _logger?.LogInformation("WebView2 engine initialized with UserDataFolder {Folder}", options.UserDataFolder);
    }

    public Task NavigateAsync(Uri uri, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(uri);
        EnsureInitialized();
        ct.ThrowIfCancellationRequested();

        _webView.CoreWebView2.Navigate(uri.AbsoluteUri);
        return Task.CompletedTask;
    }

    public Task NavigateToHtmlAsync(string html, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(html);
        EnsureInitialized();
        ct.ThrowIfCancellationRequested();

        _webView.CoreWebView2.NavigateToString(html);
        return Task.CompletedTask;
    }

    public void GoBack()
    {
        if (CanGoBack)
        {
            _webView.GoBack();
        }
    }

    public void GoForward()
    {
        if (CanGoForward)
        {
            _webView.GoForward();
        }
    }

    public void Reload()
    {
        if (_initialized)
        {
            _webView.Reload();
        }
    }

    public void Stop()
    {
        if (_initialized)
        {
            _webView.Stop();
        }
    }

    public async Task<string?> ExecuteScriptAsync(string script)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(script);
        EnsureInitialized();
        return await _webView.CoreWebView2.ExecuteScriptAsync(script);
    }

    public async Task<bool> TrySuspendAsync()
    {
        if (!_initialized)
        {
            return false;
        }

        return await _webView.CoreWebView2.TrySuspendAsync();
    }

    public Task ResumeAsync()
    {
        if (_initialized)
        {
            _webView.CoreWebView2.Resume();
        }

        return Task.CompletedTask;
    }

    public async Task<int> FindInPageAsync(string query, bool forward = true)
    {
        EnsureInitialized();
        if (string.IsNullOrEmpty(query))
        {
            return 0;
        }

        var jsonQuery = JsonSerializer.Serialize(query);
        var backwards = forward ? "false" : "true";
        var result = await _webView.CoreWebView2.ExecuteScriptAsync(
            $"window.find({jsonQuery}, false, {backwards}, true, false, true, false)");
        return string.Equals(result, "true", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
    }

    public async Task PrintAsync()
    {
        EnsureInitialized();
        await _webView.CoreWebView2.PrintAsync(null);
    }

    public async Task ClearBrowsingDataAsync()
    {
        EnsureInitialized();
        await _webView.CoreWebView2.Profile.ClearBrowsingDataAsync();
    }

    public ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return ValueTask.CompletedTask;
        }

        _disposed = true;
        if (_initialized && _webView.CoreWebView2 is { } core)
        {
            core.NavigationStarting -= OnCoreNavigationStarting;
            core.NavigationCompleted -= OnCoreNavigationCompleted;
            core.NewWindowRequested -= OnCoreNewWindowRequested;
            core.PermissionRequested -= OnCorePermissionRequested;
            core.DownloadStarting -= OnCoreDownloadStarting;
            core.DocumentTitleChanged -= OnCoreDocumentTitleChanged;
            core.IsMutedChanged -= OnCoreIsMutedChanged;
            core.IsDocumentPlayingAudioChanged -= OnCoreIsMutedChanged;
            core.StatusBarTextChanged -= OnCoreStatusBarTextChanged;
            core.SourceChanged -= OnCoreSourceChanged;
        }

        _webView.Dispose();
        return ValueTask.CompletedTask;
    }

    private void EnsureInitialized()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_initialized)
        {
            throw new InvalidOperationException("Browser engine has not been initialized.");
        }
    }

    private void OnCoreNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        IsLoading = true;
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri))
        {
            return;
        }

        var args = new NavigationEventArgs(uri, e.IsUserInitiated, e.IsRedirected);
        NavigationStarting?.Invoke(this, args);
        e.Cancel = args.Cancel;
    }

    private void OnCoreNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        IsLoading = false;
        Uri.TryCreate(_webView.CoreWebView2.Source, UriKind.Absolute, out var current);
        CurrentUri = current;

        var errorMsg = e.IsSuccess ? null : e.WebErrorStatus.ToString();
        NavigationCompleted?.Invoke(this, new NavigationCompletedEventArgs(current, e.IsSuccess, e.HttpStatusCode, errorMsg));
    }

    private void OnCoreNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri))
        {
            return;
        }

        var args = new NewWindowRequestEventArgs(uri, e.IsUserInitiated);
        NewWindowRequested?.Invoke(this, args);
        e.Handled = args.Handled;
    }

    private void OnCorePermissionRequested(object? sender, CoreWebView2PermissionRequestedEventArgs e)
    {
        var kind = e.PermissionKind switch
        {
            CoreWebView2PermissionKind.Microphone => PermissionKind.Microphone,
            CoreWebView2PermissionKind.Camera => PermissionKind.Camera,
            CoreWebView2PermissionKind.Geolocation => PermissionKind.Geolocation,
            CoreWebView2PermissionKind.Notifications => PermissionKind.Notifications,
            CoreWebView2PermissionKind.ClipboardRead => PermissionKind.ClipboardRead,
            CoreWebView2PermissionKind.Autoplay => PermissionKind.Autoplay,
            CoreWebView2PermissionKind.FileReadWrite => PermissionKind.FileReadWrite,
            _ => PermissionKind.Unknown
        };

        var args = new PermissionRequestEventArgs(e.Uri, kind, e.IsUserInitiated);
        PermissionRequested?.Invoke(this, args);

        e.State = args.Decision switch
        {
            PermissionDecision.Allow => CoreWebView2PermissionState.Allow,
            PermissionDecision.Deny => CoreWebView2PermissionState.Deny,
            _ => CoreWebView2PermissionState.Default
        };
    }

    private void OnCoreDownloadStarting(object? sender, CoreWebView2DownloadStartingEventArgs e)
    {
        if (!Uri.TryCreate(e.DownloadOperation.Uri, UriKind.Absolute, out var uri))
        {
            return;
        }

        var suggestedName = Path.GetFileName(e.ResultFilePath);
        var handle = new WebView2DownloadHandle(e.DownloadOperation, uri);
        var args = new DownloadRequestEventArgs(uri, suggestedName, (long?)e.DownloadOperation.TotalBytesToReceive, handle);
        DownloadStarting?.Invoke(this, args);

        e.Handled = args.Handled;
        if (args.Cancel)
        {
            e.Cancel = true;
            return;
        }

        if (!string.IsNullOrWhiteSpace(args.TargetPath))
        {
            e.ResultFilePath = args.TargetPath;
        }
    }

    private sealed class WebView2DownloadHandle : IDownloadHandle
    {
        private readonly CoreWebView2DownloadOperation _op;

        public WebView2DownloadHandle(CoreWebView2DownloadOperation op, Uri uri)
        {
            _op = op;
            Uri = uri;
            _op.BytesReceivedChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
            _op.StateChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        }

        public Uri Uri { get; }
        public string TargetPath => _op.ResultFilePath;
        public long? TotalBytes => (long?)_op.TotalBytesToReceive;
        public long ReceivedBytes => _op.BytesReceived;
        public bool CanPause => _op.CanResume;

        public DownloadState State => _op.State switch
        {
            CoreWebView2DownloadState.InProgress => DownloadState.InProgress,
            CoreWebView2DownloadState.Completed => DownloadState.Completed,
            _ => _op.InterruptReason == CoreWebView2DownloadInterruptReason.UserCanceled
                ? DownloadState.Cancelled
                : DownloadState.Interrupted
        };

        public event EventHandler? Changed;
        public void Cancel() => _op.Cancel();
        public void Pause() => _op.Pause();
        public void Resume() => _op.Resume();
    }

    private void OnCoreDocumentTitleChanged(object? sender, object e)
    {
        Title = _webView.CoreWebView2.DocumentTitle;
        TitleChanged?.Invoke(this, Title);
    }

    private void OnCoreIsMutedChanged(object? sender, object e)
    {
        AudioStateChanged?.Invoke(this, _webView.CoreWebView2.IsMuted);
    }

    private void OnCoreStatusBarTextChanged(object? sender, object e)
    {
        StatusTextChanged?.Invoke(this, _webView.CoreWebView2.StatusBarText);
    }

    private void OnCoreSourceChanged(object? sender, CoreWebView2SourceChangedEventArgs e)
    {
        Uri.TryCreate(_webView.CoreWebView2.Source, UriKind.Absolute, out var sourceUri);
        CurrentUri = sourceUri;
        SourceChanged?.Invoke(this, sourceUri);
    }
}
