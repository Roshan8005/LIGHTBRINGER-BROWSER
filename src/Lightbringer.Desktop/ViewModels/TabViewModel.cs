using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Lightbringer.Application.Services;
using Lightbringer.Application.Tabs;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Services;

namespace Lightbringer.Desktop.ViewModels;

/// <summary>
/// Represents a single browser tab and owns its isolated <see cref="IBrowserEngine"/> lifecycle.
/// </summary>
public sealed partial class TabViewModel : ObservableObject, IAsyncDisposable
{
    private readonly ISecureUriValidator _uriValidator;
    private readonly IBrowserPaths _paths;
    private readonly string _profileId;
    private readonly bool _isPrivate;
    private readonly string? _customUserDataFolder;
    private bool _isInternalHtmlLoad;
    private bool _isInitialized;
    private bool _disposed;

    public TabViewModel(
        BrowserTabModel model,
        IBrowserEngine engine,
        ISecureUriValidator uriValidator,
        IBrowserPaths paths,
        string profileId = "default",
        bool isPrivate = false,
        string? customUserDataFolder = null)
    {
        Model = model;
        Engine = engine;
        _uriValidator = uriValidator;
        _paths = paths;
        _profileId = string.IsNullOrWhiteSpace(profileId) ? "default" : profileId;
        _isPrivate = isPrivate;
        _customUserDataFolder = customUserDataFolder;

        _title = string.IsNullOrWhiteSpace(model.Title) ? "New Tab" : model.Title;
        _addressText = model.Uri?.AbsoluteUri ?? string.Empty;
        _isPinned = model.IsPinned;
        _isMuted = model.IsMuted;
        _workspaceId = model.WorkspaceId;
        _tabGroupId = model.TabGroupId;

        Engine.NavigationStarting += OnNavigationStarting;
        Engine.NavigationCompleted += OnNavigationCompleted;
        Engine.TitleChanged += OnTitleChanged;
        Engine.StatusTextChanged += OnStatusTextChanged;
        Engine.SourceChanged += OnSourceChanged;
        Engine.AudioStateChanged += OnAudioStateChanged;
        Engine.NewWindowRequested += OnNewWindowRequested;
        Engine.DownloadStarting += OnDownloadStarting;
        Engine.PermissionRequested += OnPermissionRequested;
    }

    public BrowserTabModel Model { get; }
    public IBrowserEngine Engine { get; }
    public string Id => Model.Id;
    public bool IsInitialized => _isInitialized;
    public DateTimeOffset LastActivatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public bool IsPlayingAudio => _isInitialized && Engine.IsPlayingAudio;

    public event EventHandler<Uri>? OpenNewTabRequested;
    public event EventHandler<DownloadRequestEventArgs>? DownloadRequested;
    public event EventHandler<PermissionRequestEventArgs>? PermissionRequested;
    public event EventHandler<Uri>? PageLoaded;
    public event EventHandler? TabStateChanged;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private string _addressText;

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _canGoBack;

    [ObservableProperty]
    private bool _canGoForward;

    [ObservableProperty]
    private bool _isPinned;

    [ObservableProperty]
    private bool _isMuted;

    [ObservableProperty]
    private bool _isActive;

    [ObservableProperty]
    private bool _isSuspended;

    [ObservableProperty]
    private double _zoomFactor = 1.0;

    [ObservableProperty]
    private string _workspaceId = "default-ws";

    [ObservableProperty]
    private string? _tabGroupId;

    [ObservableProperty]
    private string _tabGroupColorHex = "Transparent";

    public string PinnedLabel => string.IsNullOrWhiteSpace(Title) ? "N" : Title[..1].ToUpperInvariant();

    partial void OnTitleChanged(string value)
    {
        Model.Title = value;
        OnPropertyChanged(nameof(PinnedLabel));
    }

    partial void OnIsPinnedChanged(bool value)
    {
        Model.IsPinned = value;
    }

    partial void OnIsMutedChanged(bool value)
    {
        Model.IsMuted = value;
    }

    public async Task EnsureInitializedAsync(CancellationToken ct = default)
    {
        if (_disposed)
        {
            return;
        }

        LastActivatedUtc = DateTimeOffset.UtcNow;

        if (_isInitialized)
        {
            if (IsSuspended)
            {
                await Engine.ResumeAsync();
                IsSuspended = false;
            }

            return;
        }

        var homepageFolder = Path.Combine(AppContext.BaseDirectory, "Assets", "Homepage");
        Directory.CreateDirectory(_paths.HomepageDataDirectory);
        var options = new BrowserEngineOptions
        {
            UserDataFolder = _customUserDataFolder ?? _paths.GetProfileUserDataFolder(_profileId),
            IsPrivate = _isPrivate,
            AreHostObjectsAllowed = false,
            VirtualHostName = BrowserHomepageConstants.LocalHomepageHost,
            VirtualHostFolderPath = Directory.Exists(homepageFolder) ? homepageFolder : null,
            HomepageDataHostName = "lightbringer-data.local",
            HomepageDataFolderPath = _paths.HomepageDataDirectory
        };

        await Engine.InitializeAsync(options, ct);
        _isInitialized = true;

        if (Model.Uri is not null && _uriValidator.IsAllowedNavigationUri(Model.Uri))
        {
            await NavigateToUriAsync(Model.Uri, ct);
        }
        else
        {
            await LoadStartPageAsync(ct);
        }
    }

    public async Task NavigateToInputAsync(string rawInput, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return;
        }

        var targetUri = SecureUriValidator.NormalizeAddressInput(rawInput);
        if (!_uriValidator.IsAllowedNavigationUri(targetUri))
        {
            StatusText = $"Blocked unsupported scheme: {targetUri.Scheme}";
            return;
        }

        await NavigateToUriAsync(targetUri, ct);
    }

    public async Task NavigateToUriAsync(Uri uri, CancellationToken ct = default)
    {
        if (_disposed)
        {
            return;
        }

        if (!_isInitialized)
        {
            Model.Uri = uri;
            AddressText = uri.AbsoluteUri;
            return;
        }

        _isInternalHtmlLoad = false;
        Model.Uri = uri;
        AddressText = uri.AbsoluteUri;
        await Engine.NavigateAsync(uri, ct);
    }

    public async Task LoadStartPageAsync(CancellationToken ct = default)
    {
        if (!_isInitialized || _disposed)
        {
            return;
        }

        if (_isPrivate)
        {
            _isInternalHtmlLoad = true;
            Model.Uri = null;
            AddressText = string.Empty;
            Title = "Private Tab";
            StatusText = "Ready";
            await Engine.NavigateToHtmlAsync(BrowserErrorPageBuilder.BuildPrivateStartPage(), ct);
            TabStateChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        var homepageFolder = Path.Combine(AppContext.BaseDirectory, "Assets", "Homepage");
        if (File.Exists(Path.Combine(homepageFolder, "index.html")))
        {
            _isInternalHtmlLoad = false;
            Model.Uri = BrowserHomepageConstants.DefaultHomepageUri;
            AddressText = string.Empty;
            Title = "New Tab";
            StatusText = "Ready";
            await Engine.NavigateAsync(BrowserHomepageConstants.DefaultHomepageUri, ct);
            TabStateChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        _isInternalHtmlLoad = true;
        Model.Uri = null;
        AddressText = string.Empty;
        Title = "New Tab";
        StatusText = "Ready";
        await Engine.NavigateToHtmlAsync(BrowserErrorPageBuilder.BuildStartPage(), ct);
        TabStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void GoBack()
    {
        if (_isInitialized && !_disposed)
        {
            _isInternalHtmlLoad = false;
            Engine.GoBack();
        }
    }

    public void GoForward()
    {
        if (_isInitialized && !_disposed)
        {
            _isInternalHtmlLoad = false;
            Engine.GoForward();
        }
    }

    public void ReloadOrStop()
    {
        if (!_isInitialized || _disposed)
        {
            return;
        }

        if (IsLoading)
        {
            Engine.Stop();
            IsLoading = false;
            StatusText = "Stopped";
        }
        else
        {
            _isInternalHtmlLoad = false;
            Engine.Reload();
        }
    }

    public void ToggleMute()
    {
        var nextMuted = !IsMuted;
        IsMuted = nextMuted;
        if (_isInitialized && !_disposed)
        {
            Engine.IsMuted = nextMuted;
        }
    }

    public void ZoomIn() => SetZoom(ZoomFactor + 0.1);
    public void ZoomOut() => SetZoom(ZoomFactor - 0.1);
    public void ResetZoom() => SetZoom(1.0);

    public void SetZoom(double factor)
    {
        var clamped = Math.Clamp(Math.Round(factor, 2), 0.25, 5.0);
        ZoomFactor = clamped;
        if (_isInitialized && !_disposed)
        {
            Engine.ZoomFactor = clamped;
        }
    }

    public Task<int> FindInPageAsync(string query, bool forward = true)
    {
        if (!_isInitialized || _disposed)
        {
            return Task.FromResult(0);
        }

        return Engine.FindInPageAsync(query, forward);
    }

    public Task PrintAsync()
    {
        if (!_isInitialized || _disposed)
        {
            return Task.CompletedTask;
        }

        return Engine.PrintAsync();
    }

    public async Task<bool> TrySuspendIfIdleAsync()
    {
        if (!_isInitialized || _disposed || IsSuspended)
        {
            return false;
        }

        if (await Engine.TrySuspendAsync())
        {
            IsSuspended = true;
            return true;
        }

        return false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Engine.NavigationStarting -= OnNavigationStarting;
        Engine.NavigationCompleted -= OnNavigationCompleted;
        Engine.TitleChanged -= OnTitleChanged;
        Engine.StatusTextChanged -= OnStatusTextChanged;
        Engine.SourceChanged -= OnSourceChanged;
        Engine.AudioStateChanged -= OnAudioStateChanged;
        Engine.NewWindowRequested -= OnNewWindowRequested;
        Engine.DownloadStarting -= OnDownloadStarting;
        Engine.PermissionRequested -= OnPermissionRequested;

        await Engine.DisposeAsync();
    }

    private void OnNavigationStarting(object? sender, NavigationEventArgs e)
    {
        if (!_isInternalHtmlLoad && !_uriValidator.IsAllowedNavigationUri(e.Uri))
        {
            e.Cancel = true;
            StatusText = $"Blocked navigation to {e.Uri.Scheme}://";
            return;
        }

        IsLoading = true;
        if (!_isInternalHtmlLoad)
        {
            StatusText = $"Loading {e.Uri.Host}...";
        }
    }

    private void OnSourceChanged(object? sender, Uri? sourceUri)
    {
        if (!_isInternalHtmlLoad && sourceUri is not null && !sourceUri.AbsoluteUri.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            Model.Uri = sourceUri;
            AddressText = BrowserHomepageConstants.IsInternalHomepageUri(sourceUri)
                ? string.Empty
                : sourceUri.AbsoluteUri;
        }

        CanGoBack = Engine.CanGoBack;
        CanGoForward = Engine.CanGoForward;
        TabStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private async void OnNavigationCompleted(object? sender, NavigationCompletedEventArgs e)
    {
        IsLoading = false;
        CanGoBack = Engine.CanGoBack;
        CanGoForward = Engine.CanGoForward;

        if (_isInternalHtmlLoad)
        {
            _isInternalHtmlLoad = false;
            return;
        }

        if (!e.IsSuccess)
        {
            if (string.Equals(e.ErrorMessage, "OperationCanceled", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(e.ErrorMessage, "ConnectionAborted", StringComparison.OrdinalIgnoreCase))
            {
                StatusText = "Navigation cancelled";
                return;
            }

            StatusText = $"Failed to load ({e.ErrorMessage ?? "NetworkError"})";
            _isInternalHtmlLoad = true;
            var errorHtml = BrowserErrorPageBuilder.BuildErrorPage(e.Uri, e.ErrorMessage);
            await Engine.NavigateToHtmlAsync(errorHtml);
            return;
        }

        StatusText = "Done";
        if (e.Uri is not null)
        {
            PageLoaded?.Invoke(this, e.Uri);
        }
        TabStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnTitleChanged(object? sender, string title)
    {
        Title = string.IsNullOrWhiteSpace(title) ? "New Tab" : title;
        TabStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnStatusTextChanged(object? sender, string? statusText)
    {
        if (!string.IsNullOrWhiteSpace(statusText))
        {
            StatusText = statusText;
        }
        else if (!IsLoading)
        {
            StatusText = "Ready";
        }
    }

    private void OnAudioStateChanged(object? sender, bool muted)
    {
        IsMuted = muted;
    }

    private void OnNewWindowRequested(object? sender, NewWindowRequestEventArgs e)
    {
        if (_uriValidator.IsAllowedNavigationUri(e.Uri))
        {
            e.Handled = true;
            OpenNewTabRequested?.Invoke(this, e.Uri);
        }
        else
        {
            e.Handled = true;
            StatusText = $"Blocked popup to {e.Uri.Scheme}://";
        }
    }

    private void OnDownloadStarting(object? sender, DownloadRequestEventArgs e)
    {
        DownloadRequested?.Invoke(this, e);
    }

    private void OnPermissionRequested(object? sender, PermissionRequestEventArgs e)
    {
        PermissionRequested?.Invoke(this, e);
    }
}
