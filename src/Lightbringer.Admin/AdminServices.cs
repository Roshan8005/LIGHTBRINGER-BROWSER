using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Storage;

namespace Lightbringer.Admin;

/// <summary>
/// Evaluates feature flags stored in SQLite for the Phase 1 Control Center.
/// </summary>
public sealed class EntitlementService : IEntitlementService
{
    private readonly LightbringerDbContext _dbContext;

    public EntitlementService(LightbringerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public bool IsFeatureEnabled(string featureId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(featureId);
        var flag = _dbContext.FeatureFlags.Find(featureId);
        return flag?.Enabled ?? false;
    }
}

/// <summary>
/// Append-only audit logger for administrative and security-relevant events.
/// </summary>
public sealed class AuditLogger
{
    private readonly LightbringerDbContext _dbContext;

    public AuditLogger(LightbringerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task LogAsync(string actor, string action, string target, string? detailJson = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(target);

        _dbContext.AuditLogs.Add(new AuditLogEntity
        {
            Actor = actor,
            Action = action,
            Target = target,
            DetailJson = detailJson,
            CreatedUtc = DateTimeOffset.UtcNow.ToString("O")
        });

        await _dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
