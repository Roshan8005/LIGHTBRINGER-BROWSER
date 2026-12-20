using Lightbringer.Admin;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using OtpNet;
using System.Text;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class AdminTotpAuthUnitTests : IDisposable
{
    private readonly string _tempDir;
    private readonly TestDbContextFactory _factory;

    public AdminTotpAuthUnitTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LightbringerTotpUnitTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        var dbPath = Path.Combine(_tempDir, "test.db");

        var options = new DbContextOptionsBuilder<LightbringerDbContext>()
            .UseSqlite($"Data Source={dbPath}")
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

    private sealed class ManualTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private DateTimeOffset _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan amount) => _utcNow += amount;
    }

    private sealed class TestSecretProtector : ISecretProtector
    {
        public string Protect(string plaintext) => Convert.ToBase64String(Encoding.UTF8.GetBytes(plaintext));
        public string Unprotect(string protectedData) => Encoding.UTF8.GetString(Convert.FromBase64String(protectedData));
    }

    [Fact]
    public void CreateSetupChallenge_BuildsValidOtpAuthUriAndOfflinePngQr()
    {
        var audit = new AuditLogger(_factory);
        var auth = new AdminAuthService(_factory, audit);

        var challenge = auth.CreateSetupChallenge();

        Assert.False(string.IsNullOrWhiteSpace(challenge.Base32Secret));
        Assert.Equal(8, challenge.RecoveryCodes.Count);
        Assert.Equal(
            $"otpauth://totp/LightbringerBrowser:admin?secret={challenge.Base32Secret}&issuer=LightbringerBrowser&algorithm=SHA1&digits=6&period=30",
            challenge.OtpAuthUri);

        // PNG signature: 89 50 4E 47
        Assert.True(challenge.QrPngBytes.Length > 100);
        Assert.Equal(0x89, challenge.QrPngBytes[0]);
        Assert.Equal(0x50, challenge.QrPngBytes[1]);
        Assert.Equal(0x4E, challenge.QrPngBytes[2]);
        Assert.Equal(0x47, challenge.QrPngBytes[3]);
    }

    [Fact]
    public void VerifyTotpCode_AcceptsCurrentAndPlusMinusOneStep_RejectsExpired()
    {
        var audit = new AuditLogger(_factory);
        var auth = new AdminAuthService(_factory, audit);
        var challenge = auth.CreateSetupChallenge();
        var totp = new Totp(Base32Encoding.ToBytes(challenge.Base32Secret));

        var now = new DateTimeOffset(2026, 12, 19, 10, 0, 15, TimeSpan.Zero);
        var currentCode = totp.ComputeTotp(now.UtcDateTime);
        var prevStepCode = totp.ComputeTotp(now.AddSeconds(-30).UtcDateTime);
        var nextStepCode = totp.ComputeTotp(now.AddSeconds(30).UtcDateTime);
        var expiredCode = totp.ComputeTotp(now.AddSeconds(-120).UtcDateTime);

        Assert.True(auth.VerifyTotpCode(challenge.Base32Secret, currentCode, now));
        Assert.True(auth.VerifyTotpCode(challenge.Base32Secret, prevStepCode, now));
        Assert.True(auth.VerifyTotpCode(challenge.Base32Secret, nextStepCode, now));
        Assert.False(auth.VerifyTotpCode(challenge.Base32Secret, expiredCode, now));
    }

    [Fact]
    public void DpapiProtectAndUnprotect_RoundTripsSecretAndNeverStoresPlaintext()
    {
        const string secret = "JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP";
        var cipher = AdminAuthService.ProtectSecret(secret);

        Assert.NotEqual(secret, cipher);
        Assert.DoesNotContain(secret, cipher, StringComparison.Ordinal);
        Assert.Equal(secret, AdminAuthService.UnprotectSecret(cipher));
    }

    [Fact]
    public async Task RecoveryCodes_HashAndEnforceSingleUse()
    {
        var audit = new AuditLogger(_factory);
        var auth = new AdminAuthService(_factory, audit, secretProtector: new TestSecretProtector());
        var challenge = auth.CreateSetupChallenge();
        var totp = new Totp(Base32Encoding.ToBytes(challenge.Base32Secret));

        var setupResult = await auth.ActivateSetupAsync(challenge, totp.ComputeTotp());
        Assert.True(setupResult.Success);
        await auth.LockSessionAsync("test");

        var firstRecovery = challenge.RecoveryCodes[0];
        var hash = AdminAuthService.HashRecoveryCode(firstRecovery);
        Assert.True(AdminAuthService.VerifyRecoveryCodeHash(firstRecovery, hash));
        Assert.False(AdminAuthService.VerifyRecoveryCodeHash("XXXX-YYYY", hash));

        var login1 = await auth.LoginWithRecoveryCodeAsync(firstRecovery);
        Assert.True(login1.Success);
        await auth.LockSessionAsync("test");

        // Reusing the same recovery code must fail
        var login2 = await auth.LoginWithRecoveryCodeAsync(firstRecovery);
        Assert.False(login2.Success);
    }

    [Fact]
    public async Task LoginWithTotp_EnforcesFiveStrikeLockout()
    {
        var audit = new AuditLogger(_factory);
        var auth = new AdminAuthService(_factory, audit, secretProtector: new TestSecretProtector());
        var challenge = auth.CreateSetupChallenge();
        var totp = new Totp(Base32Encoding.ToBytes(challenge.Base32Secret));

        await auth.ActivateSetupAsync(challenge, totp.ComputeTotp());
        await auth.LockSessionAsync("test");

        for (var i = 1; i <= 4; i++)
        {
            var fail = await auth.LoginWithTotpAsync("000000");
            if (totp.ComputeTotp() == "000000") fail = await auth.LoginWithTotpAsync("999999");
            Assert.False(fail.Success);
            Assert.False(fail.IsLockedOut);
            Assert.Equal(5 - i, fail.RemainingAttempts);
        }

        var fifthFail = await auth.LoginWithTotpAsync("000000");
        Assert.False(fifthFail.Success);
        Assert.True(fifthFail.IsLockedOut);
        Assert.NotNull(fifthFail.LockoutUntilUtc);

        // Even a valid TOTP code is blocked while locked out
        var blockedValid = await auth.LoginWithTotpAsync(totp.ComputeTotp());
        Assert.False(blockedValid.Success);
        Assert.True(blockedValid.IsLockedOut);
    }

    [Fact]
    public async Task TryTouchActivity_ExtendsSessionUntilThirtyMinutesOfInactivity()
    {
        var now = new DateTimeOffset(2026, 12, 19, 10, 0, 15, TimeSpan.Zero);
        var timeProvider = new ManualTimeProvider(now);
        var audit = new AuditLogger(_factory);
        var auth = new AdminAuthService(_factory, audit, timeProvider, new TestSecretProtector());
        var challenge = auth.CreateSetupChallenge();
        var totp = new Totp(Base32Encoding.ToBytes(challenge.Base32Secret));

        var setup = await auth.ActivateSetupAsync(challenge, totp.ComputeTotp(now.UtcDateTime));
        Assert.True(setup.Success);

        timeProvider.Advance(TimeSpan.FromMinutes(29));
        Assert.True(auth.TryTouchActivity());
        Assert.Equal(timeProvider.GetUtcNow(), auth.LastActivityUtc);

        timeProvider.Advance(TimeSpan.FromMinutes(29));
        Assert.True(auth.TryTouchActivity());
        timeProvider.Advance(AdminAuthService.SessionInactivityTimeout);
        Assert.False(auth.TryTouchActivity());
        Assert.False(auth.IsSessionUnlocked);
        Assert.Null(await auth.RegenerateRecoveryCodesAsync(totp.ComputeTotp(timeProvider.GetUtcNow().UtcDateTime)));
    }

    [Fact]
    public async Task AuditLogger_RedactsSecretsCodesUrlsAndCapsStoredDetails()
    {
        var audit = new AuditLogger(_factory);
        const string details = """{"secret":"secret-value","token":"token-value","password":"password-value","totp":"123456","recoveryCodes":["recovery-value"],"url":"https://alice:pass@example.com/path?token=url-token&x=1","submitted":"654321"}""";

        await audit.LogAsync("admin", "admin.login_fail", "admin_auth", details);
        var stored = Assert.Single(await audit.GetLogsAsync());
        Assert.DoesNotContain("secret-value", stored.DetailJson);
        Assert.DoesNotContain("token-value", stored.DetailJson);
        Assert.DoesNotContain("password-value", stored.DetailJson);
        Assert.DoesNotContain("123456", stored.DetailJson);
        Assert.DoesNotContain("654321", stored.DetailJson);
        Assert.DoesNotContain("alice:pass@", stored.DetailJson);
        Assert.DoesNotContain("url-token", stored.DetailJson);
        Assert.Contains("[REDACTED]", stored.DetailJson);

        await audit.LogAsync("admin", "admin.setting_changed", "setting", new string('x', 600));
        var capped = (await audit.GetLogsAsync()).OrderByDescending(entry => entry.Id).First();
        Assert.Equal(512, capped.DetailJson?.Length);

        var truncatedSensitive = $"password:\"{new string('s', 600)}";
        var cappedSensitive = AuditLogger.Redact(truncatedSensitive);
        Assert.NotNull(cappedSensitive);
        Assert.True(cappedSensitive.Length <= 512);
        Assert.Contains("[REDACTED]", cappedSensitive);
        Assert.DoesNotContain(new string('s', 10), cappedSensitive);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
