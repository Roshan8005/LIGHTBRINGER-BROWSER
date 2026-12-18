using System.IO;
using Lightbringer.Application.Services;
using Lightbringer.Core.Engine;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lightbringer.Integration;

public sealed class M3ServicesTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BrowserPaths _paths;
    private readonly TestDbContextFactory _factory;

    public M3ServicesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerM3Tests", Guid.NewGuid().ToString("N"));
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
    public async Task BookmarkService_CrudCascadeAndNetscapeRoundTrip_EscapesXssAndBlocksUnsafeUrls()
    {
        var svc = new BookmarkService(_factory, _paths, new SecureUriValidator());

        var rootFolder = await svc.CreateFolderAsync("default", "Work <Scripts>");
        var childFolder = await svc.CreateFolderAsync("default", "Nested", rootFolder.Id);
        var bm = await svc.AddBookmarkAsync("default", "<b>Docs</b>", "https://learn.microsoft.com/", childFolder.Id);

        Assert.True(await svc.IsBookmarkedAsync("default", bm.Url));

        var html = await svc.ExportNetscapeHtmlAsync("default");
        Assert.Contains("&lt;Scripts&gt;", html, StringComparison.Ordinal);
        Assert.Contains("&lt;b&gt;Docs&lt;/b&gt;", html, StringComparison.Ordinal);

        // Delete root folder -> cascades to childFolder, bookmark.FolderId set null
        await svc.DeleteFolderAsync(rootFolder.Id);
        Assert.Empty(await svc.GetFoldersAsync("default"));

        // Import into a fresh profile, including a malicious javascript: link that must be skipped
        var importHtml = html + "\n<DT><A HREF=\"javascript:alert(1)\">Evil</A>\n";
        var imported = await svc.ImportNetscapeHtmlAsync("import-prof", importHtml);
        Assert.Equal(1, imported);
        var importedList = await svc.GetBookmarksAsync("import-prof");
        Assert.Single(importedList);
        Assert.Equal("https://learn.microsoft.com/", importedList[0].Url);
    }

    [Fact]
    public async Task HistoryService_RecordsNormalVisits_SkipsPrivate_AndSupportsRangeDelete()
    {
        var svc = new HistoryService(_factory, _paths, new SecureUriValidator());

        await svc.RecordVisitAsync("default", new Uri("https://private.example/"), "Secret", isPrivate: true);
        Assert.Empty(await svc.SearchHistoryAsync("default"));

        await svc.RecordVisitAsync("default", new Uri("https://example.com/"), "Example", isPrivate: false);
        await svc.RecordVisitAsync("default", new Uri("https://dotnet.microsoft.com/"), "DotNet", isPrivate: false);

        var filtered = await svc.SearchHistoryAsync("default", "dotnet");
        Assert.Single(filtered);

        await svc.DeleteRangeAsync("default", DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddMinutes(5));
        Assert.Empty(await svc.SearchHistoryAsync("default"));
    }

    [Fact]
    public async Task DownloadService_TracksStateTransitions_AndSkipsPrivate()
    {
        var svc = new DownloadService(_factory, _paths);

        var priv = await svc.RegisterDownloadAsync("default", new Uri("https://example.com/a.zip"), @"C:\a.zip", 100, isPrivate: true);
        Assert.Empty(await svc.GetDownloadsAsync("default"));

        var entity = await svc.RegisterDownloadAsync("default", new Uri("https://example.com/b.zip"), @"C:\b.zip", 1000, isPrivate: false);
        await svc.UpdateProgressAsync(entity.Id, 500, 1000, DownloadState.InProgress, isPrivate: false);
        await svc.UpdateProgressAsync(entity.Id, 1000, 1000, DownloadState.Completed, isPrivate: false);

        var list = await svc.GetDownloadsAsync("default");
        var saved = Assert.Single(list);
        Assert.Equal("Completed", saved.State);
        Assert.Equal(1000, saved.ReceivedBytes);
        Assert.NotNull(saved.CompletedUtc);
    }

    [Fact]
    public async Task SearchEngineService_PersistsPresetAndValidatesCustomTemplate()
    {
        var svc = new SearchEngineService(_factory);
        await svc.SetActiveSearchEngineAsync("default", "brave");
        var active = await svc.GetActiveSearchEngineAsync("default");
        Assert.Equal("brave", active.Id);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            svc.SetActiveSearchEngineAsync("default", "custom", "https://example.com/no-placeholder"));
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
