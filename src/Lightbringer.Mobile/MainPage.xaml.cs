using System.Collections.ObjectModel;
using Lightbringer.Application.Services;
using Lightbringer.Core.Services;

namespace Lightbringer.Mobile;

public partial class MainPage : ContentPage
{
    public sealed class MobileTabItem
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public string Title { get; set; } = "Lightbringer Global";
        public string Url { get; set; } = "about:homepage";
        public bool IsPrivate { get; init; }
        public string DisplayTitle => IsPrivate ? $"[Private] {Title}" : Title;
    }

    private readonly ISecureUriValidator _uriValidator;
    private readonly IHistoryService _historyService;
    private readonly IProfileService _profileService;
    private readonly IServiceProvider _services;
    private readonly ObservableCollection<MobileTabItem> _tabs = [];
    private readonly WebView _normalWebView = new();
    private PrivateSessionWebView _privateWebView;
    private MobileTabItem? _activeTab;
    private string? _localHomepageFilePath;

    public MainPage(
        ISecureUriValidator uriValidator,
        IHistoryService historyService,
        IProfileService profileService,
        IServiceProvider services)
    {
        InitializeComponent();
        _uriValidator = uriValidator;
        _historyService = historyService;
        _profileService = profileService;
        _services = services;
        _privateWebView = CreatePrivateWebView();
        AttachWebViewEvents(_normalWebView);
        TabsCollection.ItemsSource = _tabs;
        Loaded += OnPageLoaded;
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        if (_localHomepageFilePath is not null)
        {
            return;
        }

        await _profileService.EnsureDefaultProfileAsync();
        _localHomepageFilePath = await PrepareHomepageAssetsAsync();
        await OpenNewTabAsync("about:homepage", isPrivate: false);
    }

    private static async Task<string> PrepareHomepageAssetsAsync()
    {
        var dir = Path.Combine(FileSystem.CacheDirectory, "Homepage");
        Directory.CreateDirectory(dir);

        string[] files = ["index.html", "styles.css", "app.js"];
        foreach (var file in files)
        {
            await using var src = await FileSystem.OpenAppPackageFileAsync($"Homepage/{file}");
            var destPath = Path.Combine(dir, file);
            await using var dest = File.Create(destPath);
            await src.CopyToAsync(dest);
        }

        return Path.Combine(dir, "index.html");
    }

    private async Task OpenNewTabAsync(string url, bool isPrivate)
    {
        var tab = new MobileTabItem
        {
            Url = url,
            Title = isPrivate ? "Private Tab" : "Lightbringer Global",
            IsPrivate = isPrivate
        };
        _tabs.Add(tab);
        await ActivateTabAsync(tab);
    }

    private async Task ActivateTabAsync(MobileTabItem tab)
    {
        var wasPrivate = _activeTab?.IsPrivate == true;
        if (tab.IsPrivate && !wasPrivate)
        {
            BrowserHost.Content = _privateWebView;
            await WaitForHandlerAsync(_privateWebView);
            await ClearPrivateSessionDataAsync();
        }
        else if (wasPrivate && !tab.IsPrivate)
        {
            await ClearPrivateSessionDataAsync();
            BrowserHost.Content = _normalWebView;
        }

        _activeTab = tab;
        BrowserHost.Content = tab.IsPrivate ? _privateWebView : _normalWebView;
        TabsButton.Text = _tabs.Count.ToString();
        TabsOverlay.IsVisible = false;
        PrivateBadge.IsVisible = tab.IsPrivate;
        TopBar.BackgroundColor = tab.IsPrivate ? Color.FromArgb("#3B1D6E") : Color.FromArgb("#08162E");

        if (tab.Url == "about:homepage" && _localHomepageFilePath is not null)
        {
            AddressEntry.Text = "https://lightbringer.local/index.html";
            ActiveWebView.Source = new UrlWebViewSource { Url = new Uri(_localHomepageFilePath).AbsoluteUri };
        }
        else
        {
            AddressEntry.Text = tab.Url;
            ActiveWebView.Source = new UrlWebViewSource { Url = tab.Url };
        }
    }

    private WebView ActiveWebView => _activeTab?.IsPrivate == true ? _privateWebView : _normalWebView;

    private PrivateSessionWebView CreatePrivateWebView()
    {
        var webView = new PrivateSessionWebView();
        AttachWebViewEvents(webView);
        return webView;
    }

    private void AttachWebViewEvents(WebView webView)
    {
        webView.Navigating += OnWebViewNavigating;
        webView.Navigated += OnWebViewNavigated;
    }

    private static Task WaitForHandlerAsync(WebView webView)
    {
        if (webView.Handler is not null)
        {
            return Task.CompletedTask;
        }

        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler handlerChanged = null!;
        handlerChanged = (_, _) =>
        {
            webView.HandlerChanged -= handlerChanged;
            completion.TrySetResult(true);
        };
        webView.HandlerChanged += handlerChanged;
        return completion.Task;
    }

    private async Task ClearPrivateSessionDataAsync()
    {
#if ANDROID
        // Android WebViews in one app share the process profile; clearing this also
        // clears normal-tab cookies/storage, so private data cannot carry between modes.
        await WaitForHandlerAsync(_privateWebView);
        if (_normalWebView.Handler is null)
        {
            await WaitForHandlerAsync(_normalWebView);
        }

        foreach (var webView in new[] { _normalWebView, _privateWebView })
        {
            if (webView.Handler?.PlatformView is Android.Webkit.WebView platformWebView)
            {
                platformWebView.StopLoading();
                platformWebView.ClearCache(true);
                platformWebView.ClearFormData();
                platformWebView.ClearHistory();
            }
        }

        var cookieManager = Android.Webkit.CookieManager.Instance;
        cookieManager?.RemoveAllCookies(null);
        cookieManager?.Flush();
        Android.Webkit.WebStorage.Instance?.DeleteAllData();
#endif
        _privateWebView.Source = null;
        _privateWebView = CreatePrivateWebView();
    }

    private void NavigateActiveTabTo(string rawUrl)
    {
        var target = ResolveInputToUri(rawUrl);
        if (!_uriValidator.IsAllowedNavigationUri(target))
        {
            StatusLabel.Text = $"Blocked unsafe URI scheme: {target.Scheme}";
            return;
        }

        if (_activeTab is not null)
        {
            _activeTab.Url = target.AbsoluteUri;
        }

        AddressEntry.Text = target.AbsoluteUri;
        ActiveWebView.Source = new UrlWebViewSource { Url = target.AbsoluteUri };
    }

    private async void OnAddressCompleted(object? sender, EventArgs e)
    {
        var input = AddressEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        if (input.Equals("https://lightbringer.local/index.html", StringComparison.OrdinalIgnoreCase) ||
            input.Equals("about:homepage", StringComparison.OrdinalIgnoreCase))
        {
            if (_activeTab is not null)
            {
                _activeTab.Url = "about:homepage";
                await ActivateTabAsync(_activeTab);
            }
            return;
        }

        NavigateActiveTabTo(input);
    }

    private static Uri ResolveInputToUri(string input)
    {
        if (Uri.TryCreate(input, UriKind.Absolute, out var absolute))
        {
            return absolute;
        }

        if (!input.Contains(' ') && input.Contains('.') && Uri.TryCreate($"https://{input}", UriKind.Absolute, out var hostUri))
        {
            return hostUri;
        }

        var q = Uri.EscapeDataString(input);
        return new Uri($"https://duckduckgo.com/?q={q}");
    }

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        var isActiveWebView = sender is WebView webView && webView == ActiveWebView;
        if (e.Url.StartsWith("file://", StringComparison.OrdinalIgnoreCase) &&
            _localHomepageFilePath is not null &&
            e.Url.Contains("Homepage", StringComparison.OrdinalIgnoreCase))
        {
            if (isActiveWebView)
            {
                StatusLabel.Text = _activeTab?.IsPrivate == true ? "Private Mode — Lightbringer Global" : "Loading Lightbringer Global...";
            }
            return;
        }

        if (Uri.TryCreate(e.Url, UriKind.Absolute, out var uri) && !_uriValidator.IsAllowedNavigationUri(uri))
        {
            e.Cancel = true;
            if (isActiveWebView)
            {
                StatusLabel.Text = $"Blocked unsafe navigation: {uri.Scheme}";
            }
            return;
        }

        if (!isActiveWebView)
        {
            return;
        }

        StatusLabel.Text = $"Loading {e.Url}...";
        AddressEntry.Text = e.Url;
    }

    private async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Result != WebNavigationResult.Success)
        {
            StatusLabel.Text = $"Navigation failed: {e.Result}";
            var failedUri = Uri.TryCreate(e.Url, UriKind.Absolute, out var u) ? u : null;
            var html = BrowserErrorPageBuilder.BuildErrorPage(failedUri, e.Result.ToString());
            if (sender is WebView failedWebView)
            {
                failedWebView.Source = new HtmlWebViewSource { Html = html };
            }
            return;
        }

        if (sender is not WebView webView || webView != ActiveWebView)
        {
            return;
        }

        StatusLabel.Text = _activeTab?.IsPrivate == true ? "Private Mode (zero local history)" : "Ready";
        var isHomepage = e.Url.Contains("Homepage", StringComparison.OrdinalIgnoreCase);

        if (_activeTab is not null)
        {
            _activeTab.Url = isHomepage ? "about:homepage" : e.Url;
            _activeTab.Title = isHomepage ? "Lightbringer Global" : e.Url;
        }

        if (!isHomepage &&
            _activeTab is not null &&
            !_activeTab.IsPrivate &&
            Uri.TryCreate(e.Url, UriKind.Absolute, out var visitedUri) &&
            _uriValidator.IsAllowedNavigationUri(visitedUri))
        {
            await _historyService.RecordVisitAsync("default", visitedUri, _activeTab.Title, isPrivate: false);
        }
    }

    private void OnBackClicked(object? sender, EventArgs e)
    {
        if (ActiveWebView.CanGoBack) ActiveWebView.GoBack();
    }

    private void OnForwardClicked(object? sender, EventArgs e)
    {
        if (ActiveWebView.CanGoForward) ActiveWebView.GoForward();
    }

    private void OnReloadClicked(object? sender, EventArgs e) => ActiveWebView.Reload();

    private async void OnHomeClicked(object? sender, EventArgs e)
    {
        if (_activeTab is not null)
        {
            _activeTab.Url = "about:homepage";
            await ActivateTabAsync(_activeTab);
        }
    }

    private void OnToggleTabsClicked(object? sender, EventArgs e)
    {
        TabsOverlay.IsVisible = !TabsOverlay.IsVisible;
    }

    private async void OnNewTabClicked(object? sender, EventArgs e) => await OpenNewTabAsync("about:homepage", isPrivate: false);

    private async void OnNewPrivateTabClicked(object? sender, EventArgs e) => await OpenNewTabAsync("about:homepage", isPrivate: true);

    private async void OnTabSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is MobileTabItem tab)
        {
            TabsCollection.SelectedItem = null;
            await ActivateTabAsync(tab);
        }
    }

    private async void OnCloseTabItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not MobileTabItem tab)
        {
            return;
        }

        var wasActivePrivateTab = _activeTab == tab && tab.IsPrivate;
        var closingLastPrivateTab = tab.IsPrivate && _tabs.All(item => !item.IsPrivate || item == tab);
        _tabs.Remove(tab);
        if (_tabs.Count == 0)
        {
            await OpenNewTabAsync("about:homepage", isPrivate: false);
            return;
        }

        if (_activeTab == tab)
        {
            await ActivateTabAsync(_tabs[^1]);
        }
        else
        {
            TabsButton.Text = _tabs.Count.ToString();
        }

        if (closingLastPrivateTab && !wasActivePrivateTab && _activeTab?.IsPrivate != true)
        {
            await ClearPrivateSessionDataAsync();
        }
    }

    private async void OnOpenBookmarksClicked(object? sender, EventArgs e)
    {
        var page = _services.GetRequiredService<BookmarksPage>();
        page.Configure(_activeTab?.Url, _activeTab?.Title, NavigateActiveTabTo);
        await Navigation.PushAsync(page);
    }

    private async void OnOpenHistoryClicked(object? sender, EventArgs e)
    {
        var page = _services.GetRequiredService<HistoryPage>();
        page.Configure(NavigateActiveTabTo);
        await Navigation.PushAsync(page);
    }

    private async void OnOpenDownloadsClicked(object? sender, EventArgs e)
    {
        var page = _services.GetRequiredService<DownloadsPage>();
        await Navigation.PushAsync(page);
    }

    private async void OnOpenAdminClicked(object? sender, EventArgs e)
    {
        var adminPage = _services.GetRequiredService<AdminPage>();
        await Navigation.PushAsync(adminPage);
    }
}
