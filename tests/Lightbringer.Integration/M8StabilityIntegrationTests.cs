using System.IO;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lightbringer.Integration;

public sealed class M8StabilityIntegrationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BrowserPaths _paths;
    private readonly TestDbContextFactory _factory;

    public M8StabilityIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerM8Tests", Guid.NewGuid().ToString("N"));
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
    public void DatabaseBackupService_CreatesIntegrityVerifiedBackupAndPrunesOld()
    {
        var backup1 = DatabaseBackupService.CreatePreMigrationBackup(_paths.DatabasePath, maxRetainedBackups: 2);
        Thread.Sleep(20);
        var backup2 = DatabaseBackupService.CreatePreMigrationBackup(_paths.DatabasePath, maxRetainedBackups: 2);
        Thread.Sleep(20);
        var backup3 = DatabaseBackupService.CreatePreMigrationBackup(_paths.DatabasePath, maxRetainedBackups: 2);

        Assert.NotNull(backup3);
        Assert.True(File.Exists(backup3));

        var allBackups = Directory.GetFiles(_paths.RootDataDirectory, "lightbringer.db.bak-*");
        Assert.Equal(2, allBackups.Length);
        Assert.False(File.Exists(backup1));
    }

    [Fact]
    public async Task MarkSessionStartedAsync_ImmediatelyMarksUncleanExitOnLaunch()
    {
        var svc = new SessionSnapshotService(_factory, _paths);
        await svc.SaveSnapshotAsync(
            "default",
            "ws-default",
            [new SessionTabSnapshot("t1", "https://example.com", "Example", 0, false, true)],
            null,
            isCleanExit: true);

        await svc.MarkSessionStartedAsync("default", "ws-default");

        await using var db = _factory.CreateDbContext();
        var session = await db.Sessions.AsNoTracking().SingleAsync(s => s.ProfileId == "default");
        Assert.False(session.IsCleanExit);
    }

    [Fact]
    public async Task SessionSnapshotService_DetectsUncleanExitAndClearsOnMarkClean()
    {
        var svc = new SessionSnapshotService(_factory, _paths);
        await svc.SaveSnapshotAsync(
            "default",
            "default-ws",
            [
                new SessionTabSnapshot("t1", "https://one.example/", "One", 0, true, false),
                new SessionTabSnapshot("t2", "https://two.example/", "Two", 1, false, true)
            ],
            null,
            isCleanExit: false);

        var recovery = await svc.GetUncleanExitRecoveryAsync("default");
        Assert.NotNull(recovery);
        Assert.Equal(2, recovery!.Tabs.Count);
        Assert.Equal("https://one.example/", recovery.Tabs[0].Url);

        await svc.MarkCleanExitAsync("default");
        Assert.Null(await svc.GetUncleanExitRecoveryAsync("default"));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch (IOException) { }
        }
    }
}
