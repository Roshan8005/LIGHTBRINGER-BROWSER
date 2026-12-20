using System.Net;
using System.Text;
using Lightbringer.Admin;
using Lightbringer.Application.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class DailyTaskFeedServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BrowserPaths _paths;
    private readonly TestDbContextFactory _factory;

    public DailyTaskFeedServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerFeedUnitTests", Guid.NewGuid().ToString("N"));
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

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(responder(request));
    }

    [Fact]
    public async Task RefreshFeedAsync_AcceptsValidHttpsFeed_AndPersistsToSqliteAndJson()
    {
        const string validJson = """
        {
          "tasks": [
            {
              "id": "remote-1",
              "order": 1,
              "title": "Remote Community Task",
              "description": "Synced from GitHub",
              "platform": "YouTube",
              "refreshDate": "2026-12-19",
              "pointsLabel": "+25 LBG",
              "targetUrl": "https://www.youtube.com/@lightbringer",
              "enabled": true
            }
          ]
        }
        """;

        var service = CreateService(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(validJson, Encoding.UTF8, "application/json")
        });

        var updated = await service.RefreshFeedAsync();

        Assert.True(updated);
        var audit = new AuditLogger(_factory);
        var auth = new AdminAuthService(_factory, audit);
        var tasks = await new DailyTaskAdminService(_factory, _paths, new SecureUriValidator(), audit, auth).GetAllTasksAsync();
        Assert.Single(tasks);
        Assert.Equal("Remote Community Task", tasks[0].Title);
        Assert.True(File.Exists(Path.Combine(_paths.HomepageDataDirectory, "tasks-feed.json")));
    }

    [Fact]
    public async Task RefreshFeedAsync_RejectsOversizedPayloadOver256Kb()
    {
        var hugeBody = new string('a', DailyTaskFeedService.MaxPayloadBytes + 512);
        var service = CreateService(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(hugeBody, Encoding.UTF8, "application/json")
        });

        var updated = await service.RefreshFeedAsync();
        Assert.False(updated);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://insecure.example.com/task")]
    public async Task RefreshFeedAsync_RejectsUnsafeTargetUrls(string unsafeUrl)
    {
        var json = $$"""
        {
          "tasks": [
            {
              "id": "bad-1",
              "order": 1,
              "title": "Unsafe Task",
              "description": "Should be rejected",
              "platform": "General",
              "targetUrl": "{{unsafeUrl}}",
              "enabled": true
            }
          ]
        }
        """;

        var service = CreateService(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

        var updated = await service.RefreshFeedAsync();
        Assert.False(updated);
    }

    private DailyTaskFeedService CreateService(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        var audit = new AuditLogger(_factory);
        var validator = new SecureUriValidator();
        var auth = new AdminAuthService(_factory, audit);
        var admin = new DailyTaskAdminService(_factory, _paths, validator, audit, auth);
        var defaults = new LightbringerDefaults();
        var client = new HttpClient(new StubHttpMessageHandler(responder));
        return new DailyTaskFeedService(_factory, admin, validator, defaults, client);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
