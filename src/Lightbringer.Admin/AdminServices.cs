using System.Text.Json;
using System.Text.RegularExpressions;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Admin;

/// <summary>
/// Append-only audit logger for administrative and security-relevant events (no delete/edit API).
/// </summary>
public sealed partial class AuditLogger : IAuditLogger
{
    public const int MaxDetailLength = 512;

    private static readonly Regex SensitiveJsonPairRegex = SensitiveJsonPairPattern();
    private static readonly Regex SensitiveKvPairRegex = SensitiveKvPairPattern();
    private static readonly Regex BasicAuthUrlRegex = BasicAuthUrlPattern();
    private static readonly Regex UrlQueryRegex = UrlQueryPattern();
    private static readonly Regex SixDigitCodeRegex = SixDigitCodePattern();

    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;

    public AuditLogger(IDbContextFactory<LightbringerDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public static string? Redact(string? details, string? action = null)
    {
        if (string.IsNullOrEmpty(details))
        {
            return details;
        }

        var result = SensitiveJsonPairRegex.Replace(details, m => $"{m.Groups[1].Value}\"[REDACTED]\"");
        result = SensitiveKvPairRegex.Replace(result, m => $"{m.Groups[1].Value}[REDACTED]");
        result = BasicAuthUrlRegex.Replace(result, "$1[REDACTED]@");
        result = UrlQueryRegex.Replace(result, "?[REDACTED]");

        if (!string.IsNullOrWhiteSpace(action) &&
            (action.Contains("login", StringComparison.OrdinalIgnoreCase) ||
             action.Contains("setup", StringComparison.OrdinalIgnoreCase) ||
             action.Contains("totp", StringComparison.OrdinalIgnoreCase) ||
             action.Contains("recovery", StringComparison.OrdinalIgnoreCase) ||
             action.Contains("auth", StringComparison.OrdinalIgnoreCase)))
        {
            result = SixDigitCodeRegex.Replace(result, "[REDACTED_CODE]");
        }

        const string truncatedSuffix = "...[TRUNCATED]";
        if (result.Length > MaxDetailLength)
        {
            result = result[..(MaxDetailLength - truncatedSuffix.Length)] + truncatedSuffix;
        }

        return result;
    }

    public async Task LogAsync(string actor, string action, string target, string? detailJson = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(target);

        var safeTarget = Redact(target.Trim(), action) ?? target.Trim();
        var safeDetail = Redact(detailJson, action);

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        db.AuditLogs.Add(new AuditLogEntity
        {
            Actor = actor.Trim(),
            Action = action.Trim(),
            Target = safeTarget,
            DetailJson = safeDetail,
            CreatedUtc = DateTimeOffset.UtcNow.ToString("O")
        });

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    [GeneratedRegex("(\"(?:[^\"]*(?:secret|token|password|otp|totp|code|recovery)[^\"]*)\"\\s*:\\s*)(?:\"[^\"]*\"|\\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveJsonPairPattern();

    [GeneratedRegex("((?:secret|token|password|otp|totp|code|recovery)\\s*[=:]\\s*)[^\\s,;\"'}]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveKvPairPattern();

    [GeneratedRegex("(https?://)[^/@\\s]+:[^/@\\s]+@", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BasicAuthUrlPattern();

    [GeneratedRegex("\\?[^\\s\"'#]+", RegexOptions.CultureInvariant)]
    private static partial Regex UrlQueryPattern();

    [GeneratedRegex("\\b\\d{6}\\b", RegexOptions.CultureInvariant)]
    private static partial Regex SixDigitCodePattern();

    public async Task<IReadOnlyList<AuditLogEntity>> GetLogsAsync(string? actionFilter = null, int limit = 200, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var q = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(actionFilter))
        {
            var term = actionFilter.Trim().ToLowerInvariant();
            q = q.Where(l => l.Action.ToLower().Contains(term) || l.Target.ToLower().Contains(term));
        }

        return await q
            .OrderByDescending(l => l.Id)
            .Take(limit)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }
}

/// <summary>
/// Evaluates feature and edition entitlements. Core browsing and security/privacy protections are always enabled.
/// </summary>
public sealed class EntitlementService : IEntitlementService
{
    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;

    public EntitlementService(IDbContextFactory<LightbringerDbContext> dbFactory, EditionTier currentEdition = EditionTier.Free)
    {
        _dbFactory = dbFactory;
        CurrentEdition = currentEdition;
    }

    public EditionTier CurrentEdition { get; }

    public bool IsEditionEligible(EditionTier requiredTier) => CurrentEdition >= requiredTier;

    public bool IsFeatureEnabled(string featureId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(featureId);

        // Core browsing, security, and privacy protections are never gated behind paid tiers.
        if (featureId.StartsWith("security.", StringComparison.OrdinalIgnoreCase) ||
            featureId.StartsWith("privacy.", StringComparison.OrdinalIgnoreCase) ||
            featureId.StartsWith("core.", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        using var db = _dbFactory.CreateDbContext();
        var flag = db.FeatureFlags.AsNoTracking().FirstOrDefault(f => f.FeatureId == featureId);
        if (flag is null || !flag.Enabled)
        {
            return false;
        }

        var requiredTier = Enum.TryParse<EditionTier>(flag.EditionMin, ignoreCase: true, out var parsed)
            ? parsed
            : EditionTier.Free;

        return IsEditionEligible(requiredTier);
    }
}

/// <summary>
/// Manages feature flags in SQLite with security-flag protection, rollback snapshots, and audit logging.
/// </summary>
public sealed class FeatureRegistryService : IFeatureRegistry
{
    private static readonly HashSet<string> MandatorySecurityFlags = new(StringComparer.OrdinalIgnoreCase)
    {
        "security.tls_validation",
        "security.host_objects_blocked",
        "security.uri_scheme_validation",
        "security.private_mode_isolation"
    };

    private static readonly (string Id, bool Enabled, string EditionMin)[] DefaultFlags =
    [
        ("security.tls_validation", true, "Free"),
        ("security.host_objects_blocked", true, "Free"),
        ("security.uri_scheme_validation", true, "Free"),
        ("security.private_mode_isolation", true, "Free"),
        ("browser.split_screen", true, "Free"),
        ("browser.vertical_tabs", true, "Free"),
        ("browser.session_restore", true, "Free"),
        ("perf.idle_tab_suspension", true, "Free"),
        ("experimental.diagnostics_verbose", false, "Free")
    ];

    private sealed record FlagSnapshot(string FeatureId, bool PreviousEnabled);

    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IAuditLogger _auditLogger;
    private FlagSnapshot? _lastSnapshot;

    public FeatureRegistryService(IDbContextFactory<LightbringerDbContext> dbFactory, IAuditLogger auditLogger)
    {
        _dbFactory = dbFactory;
        _auditLogger = auditLogger;
    }

    public bool CanRollbackLastChange => _lastSnapshot is not null;

    public async Task EnsureSeededAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var existingIds = await db.FeatureFlags.Select(f => f.FeatureId).ToListAsync(ct).ConfigureAwait(false);
        var existingSet = new HashSet<string>(existingIds, StringComparer.OrdinalIgnoreCase);
        var now = DateTimeOffset.UtcNow.ToString("O");
        var added = false;

        foreach (var (id, enabled, editionMin) in DefaultFlags)
        {
            if (!existingSet.Contains(id))
            {
                db.FeatureFlags.Add(new FeatureFlagEntity
                {
                    FeatureId = id,
                    Enabled = enabled,
                    EditionMin = editionMin,
                    UpdatedUtc = now
                });
                added = true;
            }
        }

        if (added)
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyList<FeatureFlagEntity>> GetAllFlagsAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.FeatureFlags
            .AsNoTracking()
            .OrderBy(f => f.FeatureId)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<bool> SetFlagEnabledAsync(string featureId, bool enabled, string actor, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(featureId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);

        if (!enabled && MandatorySecurityFlags.Contains(featureId))
        {
            await _auditLogger.LogAsync(
                actor,
                "FEATURE_FLAG_BLOCKED",
                featureId,
                JsonSerializer.Serialize(new { attemptedEnabled = false, reason = "MandatorySecurityFlag" }),
                ct).ConfigureAwait(false);

            throw new InvalidOperationException($"Security-critical flag '{featureId}' cannot be disabled.");
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var flag = await db.FeatureFlags.FirstOrDefaultAsync(f => f.FeatureId == featureId, ct).ConfigureAwait(false);
        if (flag is null)
        {
            return false;
        }

        if (flag.Enabled == enabled)
        {
            return true;
        }

        _lastSnapshot = new FlagSnapshot(flag.FeatureId, flag.Enabled);
        flag.Enabled = enabled;
        flag.UpdatedUtc = DateTimeOffset.UtcNow.ToString("O");
        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        await _auditLogger.LogAsync(
            actor,
            "FEATURE_FLAG_UPDATED",
            featureId,
            JsonSerializer.Serialize(new { previous = _lastSnapshot.PreviousEnabled, current = enabled }),
            ct).ConfigureAwait(false);

        return true;
    }

    public async Task<bool> RollbackLastChangeAsync(string actor, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        if (_lastSnapshot is null)
        {
            return false;
        }

        var snap = _lastSnapshot;
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var flag = await db.FeatureFlags.FirstOrDefaultAsync(f => f.FeatureId == snap.FeatureId, ct).ConfigureAwait(false);
        if (flag is null)
        {
            return false;
        }

        var current = flag.Enabled;
        flag.Enabled = snap.PreviousEnabled;
        flag.UpdatedUtc = DateTimeOffset.UtcNow.ToString("O");
        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        _lastSnapshot = null;

        await _auditLogger.LogAsync(
            actor,
            "FEATURE_FLAG_ROLLBACK",
            snap.FeatureId,
            JsonSerializer.Serialize(new { rolledBackFrom = current, restoredTo = snap.PreviousEnabled }),
            ct).ConfigureAwait(false);

        return true;
    }
}
