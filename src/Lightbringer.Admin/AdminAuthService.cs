using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using OtpNet;
using QRCoder;

namespace Lightbringer.Admin;

#if WINDOWS
/// <summary>
/// Windows DPAPI secret protector scoped to the current Windows user.
/// </summary>
public sealed class DpapiSecretProtector : ISecretProtector
{
    public string Protect(string plaintext)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintext);
        var plainBytes = Encoding.UTF8.GetBytes(plaintext.Trim());
        var protectedBytes = ProtectedData.Protect(plainBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    public string Unprotect(string protectedData)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedData);
        var protectedBytes = Convert.FromBase64String(protectedData);
        var plainBytes = ProtectedData.Unprotect(protectedBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(plainBytes);
    }
}
#endif

/// <summary>
/// TOTP-based Admin Panel authentication service with pluggable secret protection,
/// offline QR code generation, salted PBKDF2 recovery codes, and 5-strike lockout.
/// </summary>
public sealed class AdminAuthService : IAdminAuthService
{
    public const string DefaultIssuer = "LightbringerBrowser";
    public const string DefaultAccountName = "admin";
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan SessionInactivityTimeout = TimeSpan.FromMinutes(30);

    private const int SecretByteLength = 20;
    private const int RecoveryCodeCount = 8;
    private const int Pbkdf2Iterations = 100_000;
    private static readonly char[] RecoveryAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".ToCharArray();

    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IAuditLogger _auditLogger;
    private readonly ISecretProtector _secretProtector;
    private readonly TimeProvider _timeProvider;

    private bool _isSessionUnlocked;
    private DateTimeOffset? _lastActivityUtc;

    public AdminAuthService(
        IDbContextFactory<LightbringerDbContext> dbFactory,
        IAuditLogger auditLogger,
        TimeProvider? timeProvider = null,
        ISecretProtector? secretProtector = null)
    {
        _dbFactory = dbFactory;
        _auditLogger = auditLogger;
        _timeProvider = timeProvider ?? TimeProvider.System;
#if WINDOWS
        _secretProtector = secretProtector ?? new DpapiSecretProtector();
#else
        _secretProtector = secretProtector ?? throw new InvalidOperationException("An ISecretProtector implementation must be registered on non-Windows platforms.");
#endif
    }

    public bool IsSessionUnlocked
    {
        get
        {
            CheckAndEnforceInactivityTimeout();
            return _isSessionUnlocked;
        }
    }

    public DateTimeOffset? LastActivityUtc => _lastActivityUtc;

    public async Task<bool> IsConfiguredAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.AdminAuth.AsNoTracking().AnyAsync(a => a.Id == 1, ct).ConfigureAwait(false);
    }

    public async Task<(bool IsLockedOut, DateTimeOffset? LockoutUntilUtc, int FailedAttempts)> GetLockoutStatusAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var auth = await db.AdminAuth.AsNoTracking().FirstOrDefaultAsync(a => a.Id == 1, ct).ConfigureAwait(false);
        if (auth is null)
        {
            return (false, null, 0);
        }

        if (DateTimeOffset.TryParse(auth.LockoutUntilUtc, out var until) && until > _timeProvider.GetUtcNow())
        {
            return (true, until, auth.FailedAttempts);
        }

        return (false, null, auth.FailedAttempts);
    }

    public AdminSetupChallenge CreateSetupChallenge()
    {
        var secretBytes = RandomNumberGenerator.GetBytes(SecretByteLength);
        var base32Secret = Base32Encoding.ToString(secretBytes);
        var uri = BuildOtpAuthUri(base32Secret);
        var qrPng = GenerateQrCodePng(uri);
        var recoveryCodes = GenerateRecoveryCodes(RecoveryCodeCount);
        return new AdminSetupChallenge(base32Secret, uri, qrPng, recoveryCodes);
    }

    public string BuildOtpAuthUri(string base32Secret, string issuer = DefaultIssuer, string accountName = DefaultAccountName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(base32Secret);
        var cleanSecret = base32Secret.Trim().Replace(" ", string.Empty).ToUpperInvariant();
        var cleanIssuer = Uri.EscapeDataString(issuer.Trim());
        var cleanAccount = Uri.EscapeDataString(accountName.Trim());
        return $"otpauth://totp/{cleanIssuer}:{cleanAccount}?secret={cleanSecret}&issuer={cleanIssuer}&algorithm=SHA1&digits=6&period=30";
    }

    public byte[] GenerateQrCodePng(string otpAuthUri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(otpAuthUri);
        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(otpAuthUri, QRCodeGenerator.ECCLevel.M);
        using var pngCode = new PngByteQRCode(qrData);
        return pngCode.GetGraphic(8);
    }

    public bool VerifyTotpCode(string base32Secret, string code, DateTimeOffset? utcNow = null)
    {
        if (string.IsNullOrWhiteSpace(base32Secret) || string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        var normalized = new string(code.Where(char.IsDigit).ToArray());
        if (normalized.Length != 6)
        {
            return false;
        }

        try
        {
            var secretBytes = Base32Encoding.ToBytes(base32Secret.Trim());
            var totp = new Totp(secretBytes, step: 30, mode: OtpHashMode.Sha1, totpSize: 6);
            var timestamp = (utcNow ?? _timeProvider.GetUtcNow()).UtcDateTime;
            return totp.VerifyTotp(timestamp, normalized, out _, new VerificationWindow(previous: 1, future: 1));
        }
        catch
        {
            return false;
        }
    }

#if WINDOWS
    public static string ProtectSecret(string base32Secret)
        => new DpapiSecretProtector().Protect(base32Secret);

    public static string UnprotectSecret(string protectedBase64)
        => new DpapiSecretProtector().Unprotect(protectedBase64);
#endif

    public static string HashRecoveryCode(string code)
    {
        var normalized = NormalizeRecoveryCode(code);
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(normalized),
            salt,
            Pbkdf2Iterations,
            HashAlgorithmName.SHA256,
            32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public static bool VerifyRecoveryCodeHash(string code, string storedHash)
    {
        var parts = storedHash.Split(':');
        if (parts.Length != 2)
        {
            return false;
        }

        try
        {
            var normalized = NormalizeRecoveryCode(code);
            var salt = Convert.FromBase64String(parts[0]);
            var expectedHash = Convert.FromBase64String(parts[1]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(normalized),
                salt,
                Pbkdf2Iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch
        {
            return false;
        }
    }

    public async Task<AdminAuthResult> ActivateSetupAsync(AdminSetupChallenge challenge, string verificationCode, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(challenge);

        if (await IsConfiguredAsync(ct).ConfigureAwait(false))
        {
            return new AdminAuthResult(false, "Admin TOTP is already configured.");
        }

        if (!VerifyTotpCode(challenge.Base32Secret, verificationCode))
        {
            return new AdminAuthResult(false, "Invalid 6-digit verification code. Check your device clock and try again.");
        }

        var now = _timeProvider.GetUtcNow().ToString("O");
        var protectedSecret = _secretProtector.Protect(challenge.Base32Secret);

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        db.AdminAuth.Add(new AdminAuthEntity
        {
            Id = 1,
            TotpSecretDpapi = protectedSecret,
            Issuer = DefaultIssuer,
            AccountName = DefaultAccountName,
            FailedAttempts = 0,
            LockoutUntilUtc = null,
            CreatedUtc = now,
            UpdatedUtc = now
        });

        foreach (var code in challenge.RecoveryCodes)
        {
            db.AdminRecoveryCodes.Add(new AdminRecoveryCodeEntity
            {
                CodeHash = HashRecoveryCode(code),
                UsedUtc = null
            });
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        _isSessionUnlocked = true;
        _lastActivityUtc = _timeProvider.GetUtcNow();

        await _auditLogger.LogAsync(
            DefaultAccountName,
            "admin.setup",
            "admin_auth",
            JsonSerializer.Serialize(new { issuer = DefaultIssuer, recoveryCodesIssued = challenge.RecoveryCodes.Count }),
            ct).ConfigureAwait(false);

        return new AdminAuthResult(true);
    }

    public async Task<AdminAuthResult> LoginWithTotpAsync(string code, CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow();
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var auth = await db.AdminAuth.FirstOrDefaultAsync(a => a.Id == 1, ct).ConfigureAwait(false);
        if (auth is null)
        {
            return new AdminAuthResult(false, "Admin TOTP is not configured yet.");
        }

        if (DateTimeOffset.TryParse(auth.LockoutUntilUtc, out var lockoutUntil) && lockoutUntil > now)
        {
            return new AdminAuthResult(
                false,
                $"Too many failed attempts. Locked until {lockoutUntil.ToLocalTime():HH:mm:ss}.",
                IsLockedOut: true,
                LockoutUntilUtc: lockoutUntil,
                RemainingAttempts: 0);
        }

        // Clear expired lockout counter if previous lockout has elapsed.
        if (auth.LockoutUntilUtc is not null && (!DateTimeOffset.TryParse(auth.LockoutUntilUtc, out var prevUntil) || prevUntil <= now))
        {
            auth.FailedAttempts = 0;
            auth.LockoutUntilUtc = null;
        }

        string secret;
        try
        {
            secret = _secretProtector.Unprotect(auth.TotpSecretDpapi);
        }
        catch
        {
            return new AdminAuthResult(false, "Unable to decrypt TOTP secret for the current Windows user.");
        }

        if (VerifyTotpCode(secret, code, now))
        {
            auth.FailedAttempts = 0;
            auth.LockoutUntilUtc = null;
            auth.UpdatedUtc = now.ToString("O");
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            _isSessionUnlocked = true;
            _lastActivityUtc = now;

            await _auditLogger.LogAsync(DefaultAccountName, "admin.login_ok", "admin_auth", null, ct).ConfigureAwait(false);
            return new AdminAuthResult(true);
        }

        return await RecordFailedAttemptAsync(db, auth, now, ct).ConfigureAwait(false);
    }

    public async Task<AdminAuthResult> LoginWithRecoveryCodeAsync(string recoveryCode, CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow();
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var auth = await db.AdminAuth.FirstOrDefaultAsync(a => a.Id == 1, ct).ConfigureAwait(false);
        if (auth is null)
        {
            return new AdminAuthResult(false, "Admin TOTP is not configured yet.");
        }

        if (DateTimeOffset.TryParse(auth.LockoutUntilUtc, out var lockoutUntil) && lockoutUntil > now)
        {
            return new AdminAuthResult(
                false,
                $"Too many failed attempts. Locked until {lockoutUntil.ToLocalTime():HH:mm:ss}.",
                IsLockedOut: true,
                LockoutUntilUtc: lockoutUntil,
                RemainingAttempts: 0);
        }

        var unusedCodes = await db.AdminRecoveryCodes
            .Where(c => c.UsedUtc == null)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var matched = unusedCodes.FirstOrDefault(c => VerifyRecoveryCodeHash(recoveryCode, c.CodeHash));
        if (matched is not null)
        {
            matched.UsedUtc = now.ToString("O");
            auth.FailedAttempts = 0;
            auth.LockoutUntilUtc = null;
            auth.UpdatedUtc = now.ToString("O");
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            _isSessionUnlocked = true;
            _lastActivityUtc = now;

            await _auditLogger.LogAsync(
                DefaultAccountName,
                "admin.recovery_used",
                "admin_recovery_codes",
                JsonSerializer.Serialize(new { recoveryCodeId = matched.Id }),
                ct).ConfigureAwait(false);

            return new AdminAuthResult(true);
        }

        return await RecordFailedAttemptAsync(db, auth, now, ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>?> RegenerateRecoveryCodesAsync(string currentTotpCode, CancellationToken ct = default)
    {
        if (!IsSessionUnlocked)
        {
            return null;
        }

        var now = _timeProvider.GetUtcNow();
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var auth = await db.AdminAuth.FirstOrDefaultAsync(a => a.Id == 1, ct).ConfigureAwait(false);
        if (auth is null)
        {
            return null;
        }

        var secret = _secretProtector.Unprotect(auth.TotpSecretDpapi);
        if (!VerifyTotpCode(secret, currentTotpCode, now))
        {
            await _auditLogger.LogAsync(DefaultAccountName, "admin.login_fail", "admin_recovery_codes", JsonSerializer.Serialize(new { reason = "regenerate_invalid_totp" }), ct).ConfigureAwait(false);
            return null;
        }

        var oldCodes = await db.AdminRecoveryCodes.ToListAsync(ct).ConfigureAwait(false);
        db.AdminRecoveryCodes.RemoveRange(oldCodes);

        var newCodes = GenerateRecoveryCodes(RecoveryCodeCount);
        foreach (var code in newCodes)
        {
            db.AdminRecoveryCodes.Add(new AdminRecoveryCodeEntity
            {
                CodeHash = HashRecoveryCode(code),
                UsedUtc = null
            });
        }

        auth.UpdatedUtc = now.ToString("O");
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        TouchActivity();

        await _auditLogger.LogAsync(
            DefaultAccountName,
            "admin.reset_totp",
            "admin_recovery_codes",
            JsonSerializer.Serialize(new { action = "regenerated_recovery_codes", count = newCodes.Count }),
            ct).ConfigureAwait(false);

        return newCodes;
    }

    public async Task<AdminAuthResult> RebindTotpAsync(string currentTotpCode, AdminSetupChallenge newChallenge, string newVerificationCode, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(newChallenge);
        if (!IsSessionUnlocked)
        {
            return new AdminAuthResult(false, "Admin session is locked or expired.");
        }

        var now = _timeProvider.GetUtcNow();

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var auth = await db.AdminAuth.FirstOrDefaultAsync(a => a.Id == 1, ct).ConfigureAwait(false);
        if (auth is null)
        {
            return new AdminAuthResult(false, "Admin TOTP is not configured.");
        }

        var currentSecret = _secretProtector.Unprotect(auth.TotpSecretDpapi);
        if (!VerifyTotpCode(currentSecret, currentTotpCode, now))
        {
            await _auditLogger.LogAsync(DefaultAccountName, "admin.login_fail", "admin_auth", JsonSerializer.Serialize(new { reason = "rebind_invalid_current_totp" }), ct).ConfigureAwait(false);
            return new AdminAuthResult(false, "Current 6-digit TOTP code is invalid.");
        }

        if (!VerifyTotpCode(newChallenge.Base32Secret, newVerificationCode, now))
        {
            return new AdminAuthResult(false, "New 6-digit TOTP code is invalid.");
        }

        auth.TotpSecretDpapi = _secretProtector.Protect(newChallenge.Base32Secret);
        auth.FailedAttempts = 0;
        auth.LockoutUntilUtc = null;
        auth.UpdatedUtc = now.ToString("O");

        var oldCodes = await db.AdminRecoveryCodes.ToListAsync(ct).ConfigureAwait(false);
        db.AdminRecoveryCodes.RemoveRange(oldCodes);
        foreach (var code in newChallenge.RecoveryCodes)
        {
            db.AdminRecoveryCodes.Add(new AdminRecoveryCodeEntity
            {
                CodeHash = HashRecoveryCode(code),
                UsedUtc = null
            });
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        TouchActivity();

        await _auditLogger.LogAsync(
            DefaultAccountName,
            "admin.reset_totp",
            "admin_auth",
            JsonSerializer.Serialize(new { action = "rebound_totp_secret" }),
            ct).ConfigureAwait(false);

        return new AdminAuthResult(true);
    }

    public void TouchActivity()
    {
        if (_isSessionUnlocked)
        {
            _lastActivityUtc = _timeProvider.GetUtcNow();
        }
    }

    public bool TryTouchActivity()
    {
        if (!IsSessionUnlocked)
        {
            return false;
        }

        TouchActivity();
        return true;
    }

    public bool CheckAndEnforceInactivityTimeout()
    {
        if (!_isSessionUnlocked || _lastActivityUtc is null)
        {
            return false;
        }

        if (_timeProvider.GetUtcNow() - _lastActivityUtc.Value >= SessionInactivityTimeout)
        {
            _isSessionUnlocked = false;
            _lastActivityUtc = null;
            return true;
        }

        return false;
    }

    public async Task LockSessionAsync(string reason = "manual", CancellationToken ct = default)
    {
        var wasUnlocked = _isSessionUnlocked;
        _isSessionUnlocked = false;
        _lastActivityUtc = null;

        if (wasUnlocked)
        {
            await _auditLogger.LogAsync(
                DefaultAccountName,
                "admin.logout",
                "admin_auth",
                JsonSerializer.Serialize(new { reason }),
                ct).ConfigureAwait(false);
        }
    }

    private async Task<AdminAuthResult> RecordFailedAttemptAsync(
        LightbringerDbContext db,
        AdminAuthEntity auth,
        DateTimeOffset now,
        CancellationToken ct)
    {
        auth.FailedAttempts += 1;
        auth.UpdatedUtc = now.ToString("O");

        if (auth.FailedAttempts >= MaxFailedAttempts)
        {
            var lockoutUntil = now.Add(LockoutDuration);
            auth.LockoutUntilUtc = lockoutUntil.ToString("O");
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            await _auditLogger.LogAsync(
                DefaultAccountName,
                "admin.lockout",
                "admin_auth",
                JsonSerializer.Serialize(new { failedAttempts = auth.FailedAttempts, lockoutUntilUtc = auth.LockoutUntilUtc }),
                ct).ConfigureAwait(false);

            return new AdminAuthResult(
                false,
                $"Too many failed attempts. Admin login locked for 5 minutes until {lockoutUntil.ToLocalTime():HH:mm:ss}.",
                IsLockedOut: true,
                LockoutUntilUtc: lockoutUntil,
                RemainingAttempts: 0);
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        var remaining = MaxFailedAttempts - auth.FailedAttempts;

        await _auditLogger.LogAsync(
            DefaultAccountName,
            "admin.login_fail",
            "admin_auth",
            JsonSerializer.Serialize(new { failedAttempts = auth.FailedAttempts, remainingAttempts = remaining }),
            ct).ConfigureAwait(false);

        return new AdminAuthResult(
            false,
            $"Invalid code. {remaining} attempt(s) remaining before 5-minute lockout.",
            IsLockedOut: false,
            LockoutUntilUtc: null,
            RemainingAttempts: remaining);
    }

    private static IReadOnlyList<string> GenerateRecoveryCodes(int count)
    {
        var codes = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var chars = new char[8];
            for (var j = 0; j < chars.Length; j++)
            {
                chars[j] = RecoveryAlphabet[RandomNumberGenerator.GetInt32(RecoveryAlphabet.Length)];
            }

            codes.Add($"{new string(chars, 0, 4)}-{new string(chars, 4, 4)}");
        }

        return codes;
    }

    private static string NormalizeRecoveryCode(string code)
    {
        return new string((code ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
    }
}
