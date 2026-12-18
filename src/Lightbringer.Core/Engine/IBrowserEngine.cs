namespace Lightbringer.Core.Engine;

/// <summary>
/// Abstraction over the underlying web rendering engine (e.g., WebView2).
/// </summary>
public interface IBrowserEngine : IAsyncDisposable
{
    Uri? CurrentUri { get; }
    string Title { get; }
    bool IsLoading { get; }
    bool CanGoBack { get; }
    bool CanGoForward { get; }
    bool IsMuted { get; set; }
    bool IsPlayingAudio { get; }
    double ZoomFactor { get; set; }

    event EventHandler<NavigationEventArgs>? NavigationStarting;
    event EventHandler<NavigationCompletedEventArgs>? NavigationCompleted;
    event EventHandler<NewWindowRequestEventArgs>? NewWindowRequested;
    event EventHandler<PermissionRequestEventArgs>? PermissionRequested;
    event EventHandler<DownloadRequestEventArgs>? DownloadStarting;
    event EventHandler<string>? TitleChanged;
    event EventHandler<bool>? AudioStateChanged;
    event EventHandler<string?>? StatusTextChanged;
    event EventHandler<Uri?>? SourceChanged;

    Task InitializeAsync(BrowserEngineOptions options, CancellationToken ct = default);
    Task NavigateAsync(Uri uri, CancellationToken ct = default);
    Task NavigateToHtmlAsync(string html, CancellationToken ct = default);
    void GoBack();
    void GoForward();
    void Reload();
    void Stop();
    Task<string?> ExecuteScriptAsync(string script);
    Task<bool> TrySuspendAsync();
    Task ResumeAsync();
    Task<int> FindInPageAsync(string query, bool forward = true);
    Task PrintAsync();
    Task ClearBrowsingDataAsync();
}
