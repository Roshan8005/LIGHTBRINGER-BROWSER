using Lightbringer.Core.Entities;

namespace Lightbringer.Core.Services;

public interface IAuditLogger
{
    Task LogAsync(string actor, string action, string target, string? detailJson = null, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLogEntity>> GetLogsAsync(string? actionFilter = null, int limit = 200, CancellationToken ct = default);
}

public interface IFeatureRegistry
{
    bool CanRollbackLastChange { get; }
    Task EnsureSeededAsync(CancellationToken ct = default);
    Task<IReadOnlyList<FeatureFlagEntity>> GetAllFlagsAsync(CancellationToken ct = default);
    Task<bool> SetFlagEnabledAsync(string featureId, bool enabled, string actor, CancellationToken ct = default);
    Task<bool> RollbackLastChangeAsync(string actor, CancellationToken ct = default);
}

public sealed record AdminSetupChallenge(
    string Base32Secret,
    string OtpAuthUri,
    byte[] QrPngBytes,
    IReadOnlyList<string> RecoveryCodes);

public sealed record AdminAuthResult(
    bool Success,
    string? ErrorMessage = null,
    bool IsLockedOut = false,
    DateTimeOffset? LockoutUntilUtc = null,
    int RemainingAttempts = 5);

public interface IAdminAuthService
{
    bool IsSessionUnlocked { get; }
    DateTimeOffset? LastActivityUtc { get; }

    Task<bool> IsConfiguredAsync(CancellationToken ct = default);
    Task<(bool IsLockedOut, DateTimeOffset? LockoutUntilUtc, int FailedAttempts)> GetLockoutStatusAsync(CancellationToken ct = default);

    AdminSetupChallenge CreateSetupChallenge();
    string BuildOtpAuthUri(string base32Secret, string issuer = "LightbringerBrowser", string accountName = "admin");
    byte[] GenerateQrCodePng(string otpAuthUri);
    bool VerifyTotpCode(string base32Secret, string code, DateTimeOffset? utcNow = null);

    Task<AdminAuthResult> ActivateSetupAsync(AdminSetupChallenge challenge, string verificationCode, CancellationToken ct = default);
    Task<AdminAuthResult> LoginWithTotpAsync(string code, CancellationToken ct = default);
    Task<AdminAuthResult> LoginWithRecoveryCodeAsync(string recoveryCode, CancellationToken ct = default);
    Task<IReadOnlyList<string>?> RegenerateRecoveryCodesAsync(string currentTotpCode, CancellationToken ct = default);
    Task<AdminAuthResult> RebindTotpAsync(string currentTotpCode, AdminSetupChallenge newChallenge, string newVerificationCode, CancellationToken ct = default);

    void TouchActivity();
    bool CheckAndEnforceInactivityTimeout();
    void EnsureSessionUnlocked();
    Task LockSessionAsync(string reason = "manual", CancellationToken ct = default);
}

public interface IDailyTaskAdminService
{
    Task EnsureSeededAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DailyTaskEntity>> GetAllTasksAsync(CancellationToken ct = default);
    Task SaveTaskAsync(DailyTaskEntity task, string actor = "admin", CancellationToken ct = default);
    Task DeleteTaskAsync(string taskId, string actor = "admin", CancellationToken ct = default);
    Task MoveTaskAsync(string taskId, int delta, string actor = "admin", CancellationToken ct = default);
    Task<string> ExportTasksFeedAsync(string? targetPath = null, CancellationToken ct = default);
}

public interface IAdminAnnouncementService
{
    Task<IReadOnlyList<AdminAnnouncementEntity>> GetAllAsync(CancellationToken ct = default);
    Task SaveAnnouncementAsync(AdminAnnouncementEntity announcement, string actor = "admin", CancellationToken ct = default);
    Task DeleteAnnouncementAsync(long id, string actor = "admin", CancellationToken ct = default);
    Task<string> ExportAnnouncementsFeedAsync(string? targetPath = null, CancellationToken ct = default);
}

public interface IDailyTaskFeedService
{
    Task<bool> RefreshFeedAsync(CancellationToken ct = default);
}

public interface ISecretProtector
{
    string Protect(string plaintext);
    string Unprotect(string protectedData);
}
