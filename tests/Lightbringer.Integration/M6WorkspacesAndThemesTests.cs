using System.IO;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lightbringer.Integration;

public sealed class M6WorkspacesAndThemesTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BrowserPaths _paths;
    private readonly TestDbContextFactory _factory;

    public M6WorkspacesAndThemesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerM6Tests", Guid.NewGuid().ToString("N"));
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
    public async Task WorkspaceService_CrudTabGroupsAndProfileIsolation()
    {
        var profiles = new ProfileService(_factory, _paths);
        var profA = await profiles.EnsureDefaultProfileAsync();
        var profB = await profiles.CreateProfileAsync("Personal");

        var wsSvc = new WorkspaceService(_factory, _paths);
        var wsA = await wsSvc.CreateWorkspaceAsync(profA.Id, "Research");
        await wsSvc.RenameWorkspaceAsync(wsA.Id, "Deep Research");

        var grp = await wsSvc.CreateTabGroupAsync(wsA.Id, "Docs", "#0284c7");
        await wsSvc.UpdateTabGroupAsync(grp.Id, "API Docs", "#0369a1", isCollapsed: true);

        var groups = await wsSvc.GetTabGroupsAsync(wsA.Id);
        Assert.Single(groups);
        Assert.True(groups[0].IsCollapsed);
        Assert.Equal("API Docs", groups[0].Title);

        // Profile B must not see Profile A's workspaces
        Assert.DoesNotContain(await wsSvc.GetWorkspacesAsync(profB.Id), w => w.Id == wsA.Id);

        await wsSvc.SetArchivedAsync(wsA.Id, true);
        Assert.DoesNotContain(await wsSvc.GetWorkspacesAsync(profA.Id, includeArchived: false), w => w.Id == wsA.Id);
        Assert.Contains(await wsSvc.GetWorkspacesAsync(profA.Id, includeArchived: true), w => w.Id == wsA.Id);
    }

    [Fact]
    public async Task ThemePreferenceService_PersistsSettingsAndResolvesSystemTheme()
    {
        var svc = new ThemePreferenceService(_factory);

        await svc.SetThemeModeAsync("default", ThemeMode.Light);
        await svc.SetTabLayoutAsync("default", TabLayoutMode.Vertical);
        await svc.SetHomepageAsync("default", "https://lightbringer.example/");

        Assert.Equal(ThemeMode.Light, await svc.GetThemeModeAsync("default"));
        Assert.Equal(TabLayoutMode.Vertical, await svc.GetTabLayoutAsync("default"));
        Assert.Equal("https://lightbringer.example/", await svc.GetHomepageAsync("default"));

        var resolved = svc.ResolveEffectiveTheme(ThemeMode.System);
        Assert.True(resolved is ThemeMode.Light or ThemeMode.Dark);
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
