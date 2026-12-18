using System.IO;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lightbringer.Integration;

public sealed class SessionSnapshotServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BrowserPaths _paths;

    public SessionSnapshotServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerSessionTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _paths = new BrowserPaths(_tempDir);
        Directory.CreateDirectory(_paths.RootDataDirectory);
    }

    private sealed class TestDbContextFactory : IDbContextFactory<LightbringerDbContext>
    {
        private readonly DbContextOptions<LightbringerDbContext> _options;

        public TestDbContextFactory(DbContextOptions<LightbringerDbContext> options) => _options = options;

        public LightbringerDbContext CreateDbContext() => new(_options);
    }

    [Fact]
    public async Task SaveSnapshotAsync_PersistsTabsAndUpdatesCleanExit()
    {
        var options = new DbContextOptionsBuilder<LightbringerDbContext>()
            .UseSqlite($"Data Source={_paths.DatabasePath}")
            .AddInterceptors(new SqlitePragmaConnectionInterceptor())
            .Options;

        var factory = new TestDbContextFactory(options);
        await using (var initDb = factory.CreateDbContext())
        {
            await initDb.Database.EnsureCreatedAsync();
        }

        var service = new SessionSnapshotService(factory, _paths);
        await service.SaveSnapshotAsync(
            "default",
            "default-ws",
            new[]
            {
                new SessionTabSnapshot("t1", "https://example.com/", "Example", 0, true, false),
                new SessionTabSnapshot("t2", "https://dotnet.microsoft.com/", ".NET", 1, false, true)
            },
            "10,20,1280,800",
            isCleanExit: false);

        await service.SaveSnapshotAsync(
            "default",
            "default-ws",
            new[]
            {
                new SessionTabSnapshot("t2", "https://dotnet.microsoft.com/", ".NET", 0, false, true)
            },
            "10,20,1280,800",
            isCleanExit: true);

        await using var verifyDb = factory.CreateDbContext();
        var session = await verifyDb.Sessions.Include(s => s.Tabs).SingleAsync();
        Assert.True(session.IsCleanExit);
        Assert.Equal("10,20,1280,800", session.WindowBounds);
        Assert.Single(session.Tabs);
        Assert.Equal("https://dotnet.microsoft.com/", session.Tabs.Single().Url);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            try
            {
                Directory.Delete(_tempDir, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }
}
