using System.IO;
using Lightbringer.Admin;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lightbringer.Integration;

public sealed class M7AdminServicesTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BrowserPaths _paths;
    private readonly TestDbContextFactory _factory;

    public M7AdminServicesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerM7Tests", Guid.NewGuid().ToString("N"));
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

    [Theory]
    [InlineData("security.tls_validation")]
    [InlineData("security.host_objects_blocked")]
    [InlineData("security.uri_scheme_validation")]
    [InlineData("security.private_mode_isolation")]
    public async Task FeatureRegistry_BlocksDisablingMandatorySecurityFlags(string flagId)
    {
        var audit = new AuditLogger(_factory);
        var auth = await CreateUnlockedAuthAsync(audit);
        var registry = new FeatureRegistryService(_factory, audit, auth);
        await registry.EnsureSeededAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            registry.SetFlagEnabledAsync(flagId, enabled: false, actor: "TestActor"));

        var logs = await audit.GetLogsAsync("FEATURE_FLAG_BLOCKED");
        Assert.Contains(logs, l => l.Target == flagId);
    }

    [Fact]
    public async Task FeatureRegistry_ToggleAndRollback_RestoresPreviousStateAndLogsAudit()
    {
        var audit = new AuditLogger(_factory);
        var auth = await CreateUnlockedAuthAsync(audit);
        var registry = new FeatureRegistryService(_factory, audit, auth);
        await registry.EnsureSeededAsync();

        Assert.True(await registry.SetFlagEnabledAsync("experimental.diagnostics_verbose", true, "Founder"));
        Assert.True(registry.CanRollbackLastChange);

        var flagsAfterEnable = await registry.GetAllFlagsAsync();
        Assert.True(flagsAfterEnable.First(f => f.FeatureId == "experimental.diagnostics_verbose").Enabled);

        Assert.True(await registry.RollbackLastChangeAsync("Founder"));
        Assert.False(registry.CanRollbackLastChange);

        var flagsAfterRollback = await registry.GetAllFlagsAsync();
        Assert.False(flagsAfterRollback.First(f => f.FeatureId == "experimental.diagnostics_verbose").Enabled);

        var logs = await audit.GetLogsAsync();
        Assert.Contains(logs, l => l.Action == "FEATURE_FLAG_UPDATED" && l.Target == "experimental.diagnostics_verbose");
        Assert.Contains(logs, l => l.Action == "FEATURE_FLAG_ROLLBACK" && l.Target == "experimental.diagnostics_verbose");
    }

    private async Task<AdminAuthService> CreateUnlockedAuthAsync(AuditLogger audit)
    {
        var auth = new AdminAuthService(_factory, audit);
        var challenge = auth.CreateSetupChallenge();
        var setup = await auth.ActivateSetupAsync(
            challenge,
            new OtpNet.Totp(OtpNet.Base32Encoding.ToBytes(challenge.Base32Secret)).ComputeTotp());
        Assert.True(setup.Success);
        return auth;
    }

    [Fact]
    public async Task EntitlementService_NeverGatesCoreOrPrivacy_AndChecksPaidTierFlags()
    {
        await using (var db = _factory.CreateDbContext())
        {
            db.FeatureFlags.Add(new FeatureFlagEntity
            {
                FeatureId = "pro.automation_api",
                Enabled = true,
                EditionMin = "Pro",
                UpdatedUtc = DateTimeOffset.UtcNow.ToString("O")
            });
            await db.SaveChangesAsync();
        }

        var free = new EntitlementService(_factory, EditionTier.Free);
        Assert.True(free.IsFeatureEnabled("security.tls_validation"));
        Assert.True(free.IsFeatureEnabled("privacy.private_mode"));
        Assert.True(free.IsFeatureEnabled("core.tabs"));
        Assert.False(free.IsFeatureEnabled("pro.automation_api"));

        var pro = new EntitlementService(_factory, EditionTier.Pro);
        Assert.True(pro.IsFeatureEnabled("pro.automation_api"));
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
