using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

/// <summary>
/// Manages workspaces and tab groups per profile in SQLite.
/// </summary>
public sealed class WorkspaceService : IWorkspaceService
{
    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IBrowserPaths _paths;

    public WorkspaceService(IDbContextFactory<LightbringerDbContext> dbFactory, IBrowserPaths paths)
    {
        _dbFactory = dbFactory;
        _paths = paths;
    }

    public async Task<WorkspaceEntity> EnsureDefaultWorkspaceAsync(string profileId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await ProfileEnsureHelper.EnsureProfileExistsAsync(db, _paths, profileId, ct).ConfigureAwait(false);

        var existing = await db.Workspaces
            .Where(w => w.ProfileId == profileId && !w.IsArchived)
            .OrderBy(w => w.SortOrder)
            .ThenBy(w => w.CreatedUtc)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            return existing;
        }

        var ws = new WorkspaceEntity
        {
            Id = profileId == "default" ? "default-ws" : $"ws-{profileId}",
            ProfileId = profileId,
            Name = "Default Workspace",
            SortOrder = 0,
            CreatedUtc = DateTimeOffset.UtcNow.ToString("O")
        };
        db.Workspaces.Add(ws);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return ws;
    }

    public async Task<IReadOnlyList<WorkspaceEntity>> GetWorkspacesAsync(string profileId, bool includeArchived = false, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var query = db.Workspaces.AsNoTracking().Where(w => w.ProfileId == profileId);
        if (!includeArchived)
        {
            query = query.Where(w => !w.IsArchived);
        }

        return await query
            .OrderBy(w => w.SortOrder)
            .ThenBy(w => w.CreatedUtc)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<WorkspaceEntity> CreateWorkspaceAsync(string profileId, string name, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await ProfileEnsureHelper.EnsureProfileExistsAsync(db, _paths, profileId, ct).ConfigureAwait(false);

        var maxOrder = await db.Workspaces
            .Where(w => w.ProfileId == profileId)
            .Select(w => (int?)w.SortOrder)
            .MaxAsync(ct)
            .ConfigureAwait(false) ?? 0;

        var ws = new WorkspaceEntity
        {
            Id = $"ws-{Guid.NewGuid().ToString("N")[..8]}",
            ProfileId = profileId,
            Name = name.Trim(),
            SortOrder = maxOrder + 1,
            CreatedUtc = DateTimeOffset.UtcNow.ToString("O")
        };

        db.Workspaces.Add(ws);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return ws;
    }

    public async Task RenameWorkspaceAsync(string workspaceId, string newName, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var ws = await db.Workspaces.FirstOrDefaultAsync(w => w.Id == workspaceId, ct).ConfigureAwait(false);
        if (ws is not null)
        {
            ws.Name = newName.Trim();
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task SetArchivedAsync(string workspaceId, bool isArchived, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var ws = await db.Workspaces.FirstOrDefaultAsync(w => w.Id == workspaceId, ct).ConfigureAwait(false);
        if (ws is not null)
        {
            ws.IsArchived = isArchived;
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyList<TabGroupEntity>> GetTabGroupsAsync(string workspaceId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.TabGroups
            .AsNoTracking()
            .Where(g => g.WorkspaceId == workspaceId)
            .OrderBy(g => g.Title)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<TabGroupEntity> CreateTabGroupAsync(string workspaceId, string title, string colorHex = "#d97706", CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var group = new TabGroupEntity
        {
            Id = $"grp-{Guid.NewGuid().ToString("N")[..8]}",
            WorkspaceId = workspaceId,
            Title = title.Trim(),
            ColorHex = string.IsNullOrWhiteSpace(colorHex) ? "#d97706" : colorHex.Trim(),
            IsCollapsed = false
        };

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        db.TabGroups.Add(group);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return group;
    }

    public async Task UpdateTabGroupAsync(string groupId, string title, string colorHex, bool isCollapsed, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var group = await db.TabGroups.FirstOrDefaultAsync(g => g.Id == groupId, ct).ConfigureAwait(false);
        if (group is not null)
        {
            group.Title = title.Trim();
            group.ColorHex = string.IsNullOrWhiteSpace(colorHex) ? group.ColorHex : colorHex.Trim();
            group.IsCollapsed = isCollapsed;
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task DeleteTabGroupAsync(string groupId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var group = await db.TabGroups.FirstOrDefaultAsync(g => g.Id == groupId, ct).ConfigureAwait(false);
        if (group is not null)
        {
            db.TabGroups.Remove(group);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }
}
