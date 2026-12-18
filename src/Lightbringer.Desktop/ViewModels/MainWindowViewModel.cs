using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lightbringer.Application.Services;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Services;

namespace Lightbringer.Desktop.ViewModels;

/// <summary>
/// ViewModel for the main browser shell window. Communicates strictly with <see cref="IBrowserEngine"/>.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IBrowserEngine _engine;
    private readonly ISecureUriValidator _uriValidator;
    private readonly IBrowserPaths _paths;
    private bool _isInternalHtmlLoad;
    private bool _isInitialized;

    public MainWindowViewModel(
        IBrowserEngine engine,
        ISecureUriValidator uriValidator,
        IBrowserPaths paths)
    {
        _engine = engine;
        _uriValidator = uriValidator;
        _paths = paths;

        _engine.NavigationStarting += OnNavigationStarting;
        _engine.NavigationCompleted += OnNavigationCompleted;
        _engine.TitleChanged += OnTitleChanged;
        _engine.StatusTextChanged += OnStatusTextChanged;
        _engine.SourceChanged += OnSourceChanged;
    }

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
    public string ReloadOrStopTooltip => IsLoading ? "Stop loading" : "Reload page";

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (_isInitialized)
        {
            return;
        }

        var options = new BrowserEngineOptions
        {
            UserDataFolder = _paths.GetProfileUserDataFolder("default"),
            IsPrivate = false,
            AreHostObjectsAllowed = false
        };

        await _engine.InitializeAsync(options, ct);
        _isInitialized = true;

        await LoadStartPageAsync(ct);
    }

    [RelayCommand]
    private async Task NavigateAsync()
    {
        if (!_isInitialized || string.IsNullOrWhiteSpace(AddressText))
        {
            return;
        }

        var targetUri = SecureUriValidator.NormalizeAddressInput(AddressText);
        if (!_uriValidator.IsAllowedNavigationUri(targetUri))
        {
            StatusText = $"Blocked unsupported scheme: {targetUri.Scheme}";
            return;
        }

        _isInternalHtmlLoad = false;
        AddressText = targetUri.AbsoluteUri;
        await _engine.NavigateAsync(targetUri);
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void GoBack()
    {
        _isInternalHtmlLoad = false;
        _engine.GoBack();
    }

    [RelayCommand(CanExecute = nameof(CanGoForward))]
    private void GoForward()
    {
        _isInternalHtmlLoad = false;
        _engine.GoForward();
    }

    [RelayCommand]
    private void ReloadOrStop()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (IsLoading)
        {
            _engine.Stop();
            IsLoading = false;
            StatusText = "Stopped";
        }
        else
        {
            _isInternalHtmlLoad = false;
            _engine.Reload();
        }
    }

    [RelayCommand]
    private async Task HomeAsync()
    {
        if (!_isInitialized)
        {
            return;
        }

        await LoadStartPageAsync();
    }

    private async Task LoadStartPageAsync(CancellationToken ct = default)
    {
        _isInternalHtmlLoad = true;
        AddressText = string.Empty;
        StatusText = "Ready";
        await _engine.NavigateToHtmlAsync(BrowserErrorPageBuilder.BuildStartPage(), ct);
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
            AddressText = sourceUri.AbsoluteUri;
        }

        CanGoBack = _engine.CanGoBack;
        CanGoForward = _engine.CanGoForward;
    }

    private async void OnNavigationCompleted(object? sender, NavigationCompletedEventArgs e)
    {
        IsLoading = false;
        CanGoBack = _engine.CanGoBack;
        CanGoForward = _engine.CanGoForward;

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
            await _engine.NavigateToHtmlAsync(errorHtml);
            return;
        }

        StatusText = "Done";
    }

    private void OnTitleChanged(object? sender, string title)
    {
        WindowTitle = string.IsNullOrWhiteSpace(title)
            ? "Lightbringer Browser"
            : $"{title} — Lightbringer Browser";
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
}
