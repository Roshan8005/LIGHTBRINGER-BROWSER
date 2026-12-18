using Lightbringer.Core.Engine;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

/// <summary>
/// Manages per-origin site permissions in SQLite, skipping persistence in private mode.
/// </summary>
public sealed class PermissionService : IPermissionService
{
    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IBrowserPaths _paths;

    public PermissionService(IDbContextFactory<LightbringerDbContext> dbFactory, IBrowserPaths paths)
    {
        _dbFactory = dbFactory;
        _paths = paths;
    }

    public async Task<PermissionDecision?> GetDecisionAsync(
        string profileId,
        string origin,
        PermissionKind kind,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var kindStr = kind.ToString();
        var row = await db.Permissions
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProfileId == profileId && p.Origin == origin && p.PermissionKind == kindStr, ct)
            .ConfigureAwait(false);

        if (row is null || !Enum.TryParse<PermissionDecision>(row.Decision, out var parsed))
        {
            return null;
        }

        return parsed;
    }

    public async Task SetDecisionAsync(
        string profileId,
        string origin,
        PermissionKind kind,
        PermissionDecision decision,
        bool isPrivate,
        CancellationToken ct = default)
    {
        if (isPrivate)
        {
            return;
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await ProfileEnsureHelper.EnsureProfileExistsAsync(db, _paths, profileId, ct).ConfigureAwait(false);

        var kindStr = kind.ToString();
        var now = DateTimeOffset.UtcNow.ToString("O");
        var existing = await db.Permissions
            .FirstOrDefaultAsync(p => p.ProfileId == profileId && p.Origin == origin && p.PermissionKind == kindStr, ct)
            .ConfigureAwait(false);

        if (existing is null)
        {
            db.Permissions.Add(new PermissionEntity
            {
                Id = Guid.NewGuid().ToString("N"),
                ProfileId = profileId,
                Origin = origin,
                PermissionKind = kindStr,
                Decision = decision.ToString(),
                UpdatedUtc = now
            });
        }
        else
        {
            existing.Decision = decision.ToString();
            existing.UpdatedUtc = now;
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<PermissionEntity>> GetPermissionsAsync(string profileId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.Permissions
            .AsNoTracking()
            .Where(p => p.ProfileId == profileId)
            .OrderBy(p => p.Origin)
            .ThenBy(p => p.PermissionKind)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task DeletePermissionAsync(string permissionId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var row = await db.Permissions.FirstOrDefaultAsync(p => p.Id == permissionId, ct).ConfigureAwait(false);
        if (row is not null)
        {
            db.Permissions.Remove(row);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task ClearPermissionsAsync(string profileId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var rows = await db.Permissions.Where(p => p.ProfileId == profileId).ToListAsync(ct).ConfigureAwait(false);
        if (rows.Count > 0)
        {
            db.Permissions.RemoveRange(rows);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }
}
