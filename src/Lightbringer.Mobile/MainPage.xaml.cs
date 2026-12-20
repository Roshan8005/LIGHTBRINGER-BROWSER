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
        OpenNewTab("about:homepage", isPrivate: false);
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

    private void OpenNewTab(string url, bool isPrivate)
    {
        if (isPrivate)
        {
            ClearPrivateBrowsingData();
        }

        var tab = new MobileTabItem
        {
            Url = url,
            Title = isPrivate ? "Private Tab" : "Lightbringer Global",
            IsPrivate = isPrivate
        };
        _tabs.Add(tab);
        ActivateTab(tab);
    }

    private void ActivateTab(MobileTabItem tab)
    {
        var leavingPrivate = _activeTab?.IsPrivate == true && !tab.IsPrivate;
        if (leavingPrivate || tab.IsPrivate)
        {
            ClearPrivateBrowsingData();
        }

        _activeTab = tab;
        TabsButton.Text = _tabs.Count.ToString();
        TabsOverlay.IsVisible = false;
        PrivateBadge.IsVisible = tab.IsPrivate;
        TopBar.BackgroundColor = tab.IsPrivate ? Color.FromArgb("#3B1D6E") : Color.FromArgb("#08162E");

        if (tab.Url == "about:homepage" && _localHomepageFilePath is not null)
        {
            AddressEntry.Text = "https://lightbringer.local/index.html";
            BrowserWebView.Source = new UrlWebViewSource { Url = new Uri(_localHomepageFilePath).AbsoluteUri };
        }
        else
        {
            AddressEntry.Text = tab.Url;
            BrowserWebView.Source = new UrlWebViewSource { Url = tab.Url };
        }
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
        BrowserWebView.Source = new UrlWebViewSource { Url = target.AbsoluteUri };
    }

    private void OnAddressCompleted(object? sender, EventArgs e)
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
                ActivateTab(_activeTab);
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
        if (e.Url.StartsWith("file://", StringComparison.OrdinalIgnoreCase) &&
            _localHomepageFilePath is not null &&
            e.Url.Contains("Homepage", StringComparison.OrdinalIgnoreCase))
        {
            StatusLabel.Text = _activeTab?.IsPrivate == true ? "Private Mode — Lightbringer Global" : "Loading Lightbringer Global...";
            return;
        }

        if (Uri.TryCreate(e.Url, UriKind.Absolute, out var uri) && !_uriValidator.IsAllowedNavigationUri(uri))
        {
            e.Cancel = true;
            StatusLabel.Text = $"Blocked unsafe navigation: {uri.Scheme}";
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
            BrowserWebView.Source = new HtmlWebViewSource { Html = html };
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
        if (BrowserWebView.CanGoBack) BrowserWebView.GoBack();
    }

    private void OnForwardClicked(object? sender, EventArgs e)
    {
        if (BrowserWebView.CanGoForward) BrowserWebView.GoForward();
    }

    private void OnReloadClicked(object? sender, EventArgs e) => BrowserWebView.Reload();

    private void OnHomeClicked(object? sender, EventArgs e)
    {
        if (_activeTab is not null)
        {
            _activeTab.Url = "about:homepage";
            ActivateTab(_activeTab);
        }
    }

    private void OnToggleTabsClicked(object? sender, EventArgs e)
    {
        TabsOverlay.IsVisible = !TabsOverlay.IsVisible;
    }

    private void OnNewTabClicked(object? sender, EventArgs e) => OpenNewTab("about:homepage", isPrivate: false);

    private void OnNewPrivateTabClicked(object? sender, EventArgs e) => OpenNewTab("about:homepage", isPrivate: true);

    private void OnTabSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is MobileTabItem tab)
        {
            TabsCollection.SelectedItem = null;
            ActivateTab(tab);
        }
    }

    private void OnCloseTabItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not MobileTabItem tab)
        {
            return;
        }

        _tabs.Remove(tab);
        if (tab.IsPrivate)
        {
            ClearPrivateBrowsingData();
        }

        if (_tabs.Count == 0)
        {
            OpenNewTab("about:homepage", isPrivate: false);
            return;
        }

        if (_activeTab == tab)
        {
            ActivateTab(_tabs[^1]);
        }
        else
        {
            TabsButton.Text = _tabs.Count.ToString();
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

    /// <summary>
    /// Clears cookies, cache, form data, and DOM storage when entering, switching, or closing
    /// private tabs. Note: MAUI's single-WebView host shares one process/cookie store across
    /// simultaneous tabs on Android/iOS, so private data is swept on every private boundary.
    /// </summary>
    private void ClearPrivateBrowsingData()
    {
#if ANDROID
        Android.Webkit.CookieManager.Instance?.RemoveAllCookies(null);
        Android.Webkit.CookieManager.Instance?.Flush();
        Android.Webkit.WebStorage.Instance?.DeleteAllData();
        if (BrowserWebView.Handler?.PlatformView is Android.Webkit.WebView nativeWebView)
        {
            nativeWebView.ClearCache(true);
            nativeWebView.ClearFormData();
            nativeWebView.ClearHistory();
        }
#elif IOS
        WebKit.WKWebsiteDataStore.DefaultDataStore.RemoveDataOfTypes(
            WebKit.WKWebsiteDataStore.AllWebsiteDataTypes,
            Foundation.NSDate.DistantPast,
            () => { });
#endif
    }
}
