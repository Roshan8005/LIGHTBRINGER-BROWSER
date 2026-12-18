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
