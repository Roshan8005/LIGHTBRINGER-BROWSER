using System.IO;
using Lightbringer.Application.Services;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lightbringer.Integration;

public sealed class M5PrivacyAndPermissionsTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BrowserPaths _paths;
    private readonly TestDbContextFactory _factory;

    public M5PrivacyAndPermissionsTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerM5Tests", Guid.NewGuid().ToString("N"));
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
    public async Task PermissionService_UpsertsPerOriginAndSkipsPrivateMode()
    {
        var svc = new PermissionService(_factory, _paths);
        var origin = OriginHelper.NormalizeOrigin("https://Meet.Example.com:443/room");

        // Private mode must not persist
        await svc.SetDecisionAsync("default", origin, PermissionKind.Camera, PermissionDecision.Allow, isPrivate: true);
        Assert.Null(await svc.GetDecisionAsync("default", origin, PermissionKind.Camera));

        // Normal mode persists and upserts without violating UNIQUE(profile_id, origin, permission_kind)
        await svc.SetDecisionAsync("default", origin, PermissionKind.Camera, PermissionDecision.Allow, isPrivate: false);
        Assert.Equal(PermissionDecision.Allow, await svc.GetDecisionAsync("default", origin, PermissionKind.Camera));

        await svc.SetDecisionAsync("default", origin, PermissionKind.Camera, PermissionDecision.Deny, isPrivate: false);
        Assert.Equal(PermissionDecision.Deny, await svc.GetDecisionAsync("default", origin, PermissionKind.Camera));
        Assert.Single(await svc.GetPermissionsAsync("default"));
    }

    [Fact]
    public async Task ClearBrowsingDataService_ClearsOnlyTargetProfile()
    {
        var profiles = new ProfileService(_factory, _paths);
        var profA = await profiles.EnsureDefaultProfileAsync();
        var profB = await profiles.CreateProfileAsync("Second");

        var history = new HistoryService(_factory, _paths, new SecureUriValidator());
        var downloads = new DownloadService(_factory, _paths);
        var perms = new PermissionService(_factory, _paths);

        await history.RecordVisitAsync(profA.Id, new Uri("https://a.example/"), "A", isPrivate: false);
        await history.RecordVisitAsync(profB.Id, new Uri("https://b.example/"), "B", isPrivate: false);
        await downloads.RegisterDownloadAsync(profA.Id, new Uri("https://a.example/1.zip"), @"C:\1.zip", 10, isPrivate: false);
        await downloads.RegisterDownloadAsync(profB.Id, new Uri("https://b.example/2.zip"), @"C:\2.zip", 20, isPrivate: false);
        await perms.SetDecisionAsync(profA.Id, "https://a.example", PermissionKind.Notifications, PermissionDecision.Allow, isPrivate: false);
        await perms.SetDecisionAsync(profB.Id, "https://b.example", PermissionKind.Notifications, PermissionDecision.Allow, isPrivate: false);

        var cleaner = new ClearBrowsingDataService(_factory);
        await cleaner.ClearAsync(profA.Id, new ClearBrowsingDataOptions(
            ClearHistory: true,
            ClearDownloadsHistory: true,
            ClearSitePermissions: true,
            ClearSiteStorageAndCache: false));

        Assert.Empty(await history.SearchHistoryAsync(profA.Id));
        Assert.Empty(await downloads.GetDownloadsAsync(profA.Id));
        Assert.Empty(await perms.GetPermissionsAsync(profA.Id));

        // Profile B must remain untouched
        Assert.Single(await history.SearchHistoryAsync(profB.Id));
        Assert.Single(await downloads.GetDownloadsAsync(profB.Id));
        Assert.Single(await perms.GetPermissionsAsync(profB.Id));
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
