using Lightbringer.Admin;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using OtpNet;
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
        var auth = new AdminAuthService(_factory, audit);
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
        var auth = new AdminAuthService(_factory, audit);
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

    private sealed class MutableTimeProvider(DateTimeOffset initialUtc) : TimeProvider
    {
        public DateTimeOffset UtcNowValue { get; set; } = initialUtc;
        public override DateTimeOffset GetUtcNow() => UtcNowValue;
    }

    [Fact]
    public async Task InactivityTimeout_LocksAfter30Minutes_AndTouchActivityExtendsSession()
    {
        var start = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var clock = new MutableTimeProvider(start);
        var audit = new AuditLogger(_factory);
        var auth = new AdminAuthService(_factory, audit, clock);
        var challenge = auth.CreateSetupChallenge();
        var totp = new Totp(Base32Encoding.ToBytes(challenge.Base32Secret));

        var setup = await auth.ActivateSetupAsync(challenge, totp.ComputeTotp(start.UtcDateTime));
        Assert.True(setup.Success);
        Assert.True(auth.IsSessionUnlocked);

        // Advance 20 minutes -> TouchActivity() extends window by another 30 minutes
        clock.UtcNowValue = start.AddMinutes(20);
        Assert.True(auth.IsSessionUnlocked);
        auth.TouchActivity();

        // At 45 minutes total (25 min since touch) -> still unlocked
        clock.UtcNowValue = start.AddMinutes(45);
        Assert.True(auth.IsSessionUnlocked);

        // At 51 minutes total (31 min since touch) -> auto-locked and EnsureSessionUnlocked throws
        clock.UtcNowValue = start.AddMinutes(51);
        Assert.False(auth.IsSessionUnlocked);
        Assert.Throws<UnauthorizedAccessException>(() => auth.EnsureSessionUnlocked());
    }

    [Fact]
    public async Task AuditLogger_Redact_MasksSecretsTokensCodesUrlsAndCapsLength()
    {
        var audit = new AuditLogger(_factory);
        var longNoise = new string('x', 600);

        await audit.LogAsync(
            "admin",
            "admin.login_fail",
            "https://alice:supersecret@example.com/auth?token=abc123",
            "{\"secret\":\"JBSWY3DPEHPK3PXP\",\"password\":\"hunter2\",\"otp\":\"654321\"}");

        await audit.LogAsync(
            "admin",
            "admin.task_changed",
            "daily_tasks",
            longNoise);

        var logs = await audit.GetLogsAsync(limit: 10);
        var authLog = logs.First(l => l.Action == "admin.login_fail");
        Assert.DoesNotContain("alice", authLog.Target, StringComparison.Ordinal);
        Assert.DoesNotContain("supersecret", authLog.Target, StringComparison.Ordinal);
        Assert.DoesNotContain("abc123", authLog.Target, StringComparison.Ordinal);
        Assert.DoesNotContain("JBSWY3DPEHPK3PXP", authLog.DetailJson!, StringComparison.Ordinal);
        Assert.DoesNotContain("hunter2", authLog.DetailJson!, StringComparison.Ordinal);
        Assert.DoesNotContain("654321", authLog.DetailJson!, StringComparison.Ordinal);

        var longLog = logs.First(l => l.Action == "admin.task_changed");
        Assert.True(longLog.DetailJson!.Length <= AuditLogger.MaxDetailLength);
        Assert.EndsWith("...[TRUNCATED]", longLog.DetailJson);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
