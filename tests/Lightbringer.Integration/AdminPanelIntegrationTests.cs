using System.IO;
using Lightbringer.Admin;
using Lightbringer.Application.Services;
using Lightbringer.Core.Entities;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using OtpNet;
using Xunit;

namespace Lightbringer.Integration;

public sealed class AdminPanelIntegrationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BrowserPaths _paths;
    private readonly TestDbContextFactory _factory;

    public AdminPanelIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerAdminIntegTests", Guid.NewGuid().ToString("N"));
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
        db.EnsureAdminSchemaUpgraded();
    }

    private sealed class TestDbContextFactory : IDbContextFactory<LightbringerDbContext>
    {
        private readonly DbContextOptions<LightbringerDbContext> _options;
        public TestDbContextFactory(DbContextOptions<LightbringerDbContext> options) => _options = options;
        public LightbringerDbContext CreateDbContext() => new(_options);
    }

    [Fact]
    public async Task SqlitePersistence_AdminAuthDailyTasksAnnouncements_AndZeroSecretsInAuditLogs()
    {
        var audit = new AuditLogger(_factory);
        var auth = new AdminAuthService(_factory, audit);
        var uriValidator = new SecureUriValidator();
        var tasksService = new DailyTaskAdminService(_factory, _paths, uriValidator, audit, auth);
        var announcementService = new AdminAnnouncementService(_factory, _paths, uriValidator, audit, auth);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => tasksService.SaveTaskAsync(new DailyTaskEntity
        {
            Id = "unauthorized-task",
            Title = "Must not be saved"
        }));

        // 1. Setup admin TOTP
        var challenge = auth.CreateSetupChallenge();
        var totp = new Totp(Base32Encoding.ToBytes(challenge.Base32Secret));
        var liveCode = totp.ComputeTotp();

        var setupResult = await auth.ActivateSetupAsync(challenge, liveCode);
        Assert.True(setupResult.Success);

        await using (var db = _factory.CreateDbContext())
        {
            var authRow = await db.AdminAuth.AsNoTracking().SingleAsync();
            Assert.NotEqual(challenge.Base32Secret, authRow.TotpSecretDpapi);
            Assert.Equal(8, await db.AdminRecoveryCodes.CountAsync());
        }

        // 2. Seed and modify daily tasks + verify tasks-feed.json export
        await tasksService.EnsureSeededAsync();
        var seeded = await tasksService.GetAllTasksAsync();
        Assert.Equal(10, seeded.Count);

        await tasksService.SaveTaskAsync(new DailyTaskEntity
        {
            Id = "task-custom-1",
            Title = "Watch Partner Demo",
            Description = "Explore partner channel",
            PointsLabel = "+30 LBG",
            Platform = "YouTube",
            TargetUrl = "https://www.youtube.com/@lightbringer",
            RefreshDate = "2026-12-19",
            IsEnabled = true
        });

        var feedPath = Path.Combine(_paths.HomepageDataDirectory, "tasks-feed.json");
        Assert.True(File.Exists(feedPath));
        var feedJson = await File.ReadAllTextAsync(feedPath);
        Assert.Contains("Watch Partner Demo", feedJson);

        // Reject non-https URLs in tasks
        await Assert.ThrowsAsync<ArgumentException>(() => tasksService.SaveTaskAsync(new DailyTaskEntity
        {
            Id = "bad-task",
            Title = "Bad URL",
            TargetUrl = "http://insecure.example.com"
        }));

        // 3. Persist announcement
        await announcementService.SaveAnnouncementAsync(new AdminAnnouncementEntity
        {
            Title = "v1.0.0 TOTP Admin Update",
            Message = "Admin Panel now protected by Google Authenticator TOTP.",
            VersionTag = "1.0.0",
            LinkUrl = "https://github.com/Roshan8005/LIGHTBRINGER-BROWSER",
            IsActive = true
        });

        var announcements = await announcementService.GetAllAsync();
        Assert.Single(announcements);

        // 4. Verify AuditLogger contains zero secrets, OTP codes, or recovery codes
        await auth.LockSessionAsync("test_complete");
        var logs = await audit.GetLogsAsync();
        Assert.True(logs.Count >= 3);
        foreach (var log in logs)
        {
            var combined = $"{log.Action}|{log.Target}|{log.DetailJson}";
            Assert.DoesNotContain(challenge.Base32Secret, combined, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(liveCode, combined, StringComparison.Ordinal);
            foreach (var rec in challenge.RecoveryCodes)
            {
                Assert.DoesNotContain(rec, combined, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
