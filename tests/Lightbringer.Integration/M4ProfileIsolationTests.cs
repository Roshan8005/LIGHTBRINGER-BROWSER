using System.IO;
using System.Net;
using System.Text;
using System.Windows.Threading;
using Lightbringer.Application.Services;
using Lightbringer.Core.Engine;
using Lightbringer.Storage;
using Lightbringer.WebView2;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lightbringer.Integration;

public sealed class M4ProfileIsolationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BrowserPaths _paths;
    private readonly TestDbContextFactory _factory;

    public M4ProfileIsolationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerM4Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _paths = new BrowserPaths(_tempDir);
        Directory.CreateDirectory(_paths.RootDataDirectory);

        var options = new DbContextOptionsBuilder<LightbringerDbContext>()
            .UseSqlite($"Data Source={_paths.DatabasePath}")
            .AddInterceptors(new SqlitePragmaConnectionInterceptor())
            .Options;

        _factory = new TestDbContextFactory(options);
        using var db = _factory.CreateDbContext();
        db.Database.EnsureCreated();
    }

    private sealed class TestDbContextFactory : IDbContextFactory<LightbringerDbContext>
    {
        private readonly DbContextOptions<LightbringerDbContext> _options;
        public TestDbContextFactory(DbContextOptions<LightbringerDbContext> options) => _options = options;
        public LightbringerDbContext CreateDbContext() => new(_options);
    }

    [Fact]
    public async Task ProfileService_CrudUniqueDataFolderAndLastProfileDeleteGuard()
    {
        var svc = new ProfileService(_factory, _paths);
        var def = await svc.EnsureDefaultProfileAsync();
        var work = await svc.CreateProfileAsync("Work", "briefcase", "#0369a1");

        Assert.NotEqual(def.DataFolder, work.DataFolder);
        Assert.True(Directory.Exists(def.DataFolder));
        Assert.True(Directory.Exists(work.DataFolder));

        await svc.UpdateProfileAsync(work.Id, "Work Updated", "star", "#047857");
        var fetched = await svc.GetProfileAsync(work.Id);
        Assert.Equal("Work Updated", fetched?.Name);

        await svc.DeleteProfileAsync(work.Id, deleteDiskData: true);
        Assert.False(Directory.Exists(work.DataFolder));

        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DeleteProfileAsync(def.Id));
    }

    [Fact]
    public async Task ProfileIsolation_ZeroSqlDataOverlapAcrossProfiles()
    {
        var profiles = new ProfileService(_factory, _paths);
        var profA = await profiles.EnsureDefaultProfileAsync();
        var profB = await profiles.CreateProfileAsync("Profile B");

        var bookmarks = new BookmarkService(_factory, _paths, new SecureUriValidator());
        var history = new HistoryService(_factory, _paths, new SecureUriValidator());
        var downloads = new DownloadService(_factory, _paths);
        var search = new SearchEngineService(_factory);

        await bookmarks.AddBookmarkAsync(profA.Id, "Only A", "https://a.example/");
        await history.RecordVisitAsync(profA.Id, new Uri("https://a.example/"), "Only A", isPrivate: false);
        await downloads.RegisterDownloadAsync(profA.Id, new Uri("https://a.example/f.zip"), @"C:\f.zip", 100, isPrivate: false);
        await search.SetActiveSearchEngineAsync(profA.Id, "google");

        Assert.Empty(await bookmarks.GetBookmarksAsync(profB.Id));
        Assert.Empty(await history.SearchHistoryAsync(profB.Id));
        Assert.Empty(await downloads.GetDownloadsAsync(profB.Id));
        Assert.Equal("duckduckgo", (await search.GetActiveSearchEngineAsync(profB.Id)).Id);
    }

    [Fact]
    public async Task ProfileRecovery_RecreatesMissingWebView2Folder()
    {
        var svc = new ProfileService(_factory, _paths);
        var prof = await svc.CreateProfileAsync("Recoverable");
        Directory.Delete(prof.DataFolder, recursive: true);
        Assert.False(Directory.Exists(prof.DataFolder));

        svc.EnsureProfileFolderHealthy(prof);
        Assert.True(Directory.Exists(prof.DataFolder));
    }

    [Fact]
    public async Task WebView2ProfileIsolation_ZeroCookieAndStorageOverlap()
    {
        if (!WebView2RuntimeChecker.IsRuntimeAvailable(out _))
        {
            return;
        }

        var profiles = new ProfileService(_factory, _paths);
        var profA = await profiles.CreateProfileAsync("IsoA");
        var profB = await profiles.CreateProfileAsync("IsoB");

        using var listener = new HttpListener();
        var port = Random.Shared.Next(39000, 49000);
        var prefix = $"http://127.0.0.1:{port}/";
        listener.Prefixes.Add(prefix);
        listener.Start();

        var serverTask = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                try
                {
                    var ctx = await listener.GetContextAsync();
                    var html = Encoding.UTF8.GetBytes("<!doctype html><html><body>OK</body></html>");
                    ctx.Response.ContentType = "text/html";
                    ctx.Response.ContentLength64 = html.Length;
                    await ctx.Response.OutputStream.WriteAsync(html);
                    ctx.Response.Close();
                }
                catch
                {
                    break;
                }
            }
        });

        string? cookieB = null;
        string? storageB = null;
        Exception? threadError = null;

        var staThread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));

            async Task RunAsync()
            {
                System.Windows.Window? hostWindow = null;
                try
                {
                    await using var engineA = new WebView2BrowserEngine();
                    await using var engineB = new WebView2BrowserEngine();

                    var panel = new System.Windows.Controls.Grid();
                    panel.Children.Add(engineA.VisualControl);
                    panel.Children.Add(engineB.VisualControl);
                    hostWindow = new System.Windows.Window
                    {
                        Content = panel,
                        Width = 200,
                        Height = 200,
                        Left = -10000,
                        Top = -10000,
                        ShowInTaskbar = false,
                        ShowActivated = false,
                        WindowStyle = System.Windows.WindowStyle.None
                    };
                    hostWindow.Show();

                    await engineA.InitializeAsync(new BrowserEngineOptions { UserDataFolder = profA.DataFolder });
                    await engineB.InitializeAsync(new BrowserEngineOptions { UserDataFolder = profB.DataFolder });

                    await NavigateAndWaitAsync(engineA, new Uri(prefix));
                    await engineA.ExecuteScriptAsync("document.cookie = 'lb_iso=secretA; path=/'; localStorage.setItem('lb_key', 'valA');");

                    await NavigateAndWaitAsync(engineB, new Uri(prefix));
                    cookieB = await engineB.ExecuteScriptAsync("document.cookie");
                    storageB = await engineB.ExecuteScriptAsync("localStorage.getItem('lb_key')");
                }
                catch (Exception ex)
                {
                    threadError = ex;
                }
                finally
                {
                    hostWindow?.Close();
                    dispatcher.InvokeShutdown();
                }
            }

            dispatcher.BeginInvoke(async () => await RunAsync());
            Dispatcher.Run();
        });

        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        staThread.Join(TimeSpan.FromSeconds(30));

        listener.Stop();
        await Task.WhenAny(serverTask, Task.Delay(500));

        Assert.Null(threadError);
        Assert.Equal("\"\"", cookieB);
        Assert.Equal("null", storageB);
    }

    private static async Task NavigateAndWaitAsync(WebView2BrowserEngine engine, Uri uri)
    {
        var tcs = new TaskCompletionSource<bool>();
        void Handler(object? s, NavigationCompletedEventArgs e) => tcs.TrySetResult(e.IsSuccess);
        engine.NavigationCompleted += Handler;
        try
        {
            await engine.NavigateAsync(uri);
            await tcs.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            engine.NavigationCompleted -= Handler;
        }
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch (IOException) { }
        }
    }
}
