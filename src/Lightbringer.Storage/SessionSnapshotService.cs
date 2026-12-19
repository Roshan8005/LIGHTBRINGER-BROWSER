using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

/// <summary>
/// Persists open tab snapshots to SQLite for session restore and crash recovery.
/// </summary>
public sealed class SessionSnapshotService : ISessionSnapshotService
{
    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IBrowserPaths _paths;

    public SessionSnapshotService(IDbContextFactory<LightbringerDbContext> dbFactory, IBrowserPaths paths)
    {
        _dbFactory = dbFactory;
        _paths = paths;
    }

    public async Task MarkSessionStartedAsync(string profileId, string workspaceId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow.ToString("O");

        if (!await db.Profiles.AnyAsync(p => p.Id == profileId, ct).ConfigureAwait(false))
        {
            db.Profiles.Add(new ProfileEntity
            {
                Id = profileId,
                Name = "Default",
                DataFolder = _paths.GetProfileUserDataFolder(profileId),
                IsDefault = profileId == "default",
                CreatedUtc = now,
                UpdatedUtc = now
            });
        }

        if (!await db.Workspaces.AnyAsync(w => w.Id == workspaceId, ct).ConfigureAwait(false))
        {
            db.Workspaces.Add(new WorkspaceEntity
            {
                Id = workspaceId,
                ProfileId = profileId,
                Name = "Default Workspace",
                SortOrder = 0,
                CreatedUtc = now
            });
        }

        var sessionId = $"session-{profileId}";
        var existingSession = await db.Sessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct).ConfigureAwait(false);
        if (existingSession is null)
        {
            db.Sessions.Add(new SessionEntity
            {
                Id = sessionId,
                ProfileId = profileId,
                SavedUtc = now,
                IsCleanExit = false
            });
        }
        else
        {
            existingSession.IsCleanExit = false;
            existingSession.SavedUtc = now;
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task SaveSnapshotAsync(
        string profileId,
        string workspaceId,
        IReadOnlyList<SessionTabSnapshot> tabs,
        string? windowBounds,
        bool isCleanExit,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentNullException.ThrowIfNull(tabs);

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow.ToString("O");

        if (!await db.Profiles.AnyAsync(p => p.Id == profileId, ct).ConfigureAwait(false))
        {
            db.Profiles.Add(new ProfileEntity
            {
                Id = profileId,
                Name = "Default",
                DataFolder = _paths.GetProfileUserDataFolder(profileId),
                IsDefault = profileId == "default",
                CreatedUtc = now,
                UpdatedUtc = now
            });
        }

        if (!await db.Workspaces.AnyAsync(w => w.Id == workspaceId, ct).ConfigureAwait(false))
        {
            db.Workspaces.Add(new WorkspaceEntity
            {
                Id = workspaceId,
                ProfileId = profileId,
                Name = "Default Workspace",
                SortOrder = 0,
                CreatedUtc = now
            });
        }

        var sessionId = $"session-{profileId}";
        var existingSession = await db.Sessions
            .Include(s => s.Tabs)
            .FirstOrDefaultAsync(s => s.Id == sessionId, ct)
            .ConfigureAwait(false);

        if (existingSession is null)
        {
            existingSession = new SessionEntity
            {
                Id = sessionId,
                ProfileId = profileId,
                WindowBounds = windowBounds,
                SavedUtc = now,
                IsCleanExit = isCleanExit
            };
            db.Sessions.Add(existingSession);
        }
        else
        {
            existingSession.WindowBounds = windowBounds;
            existingSession.SavedUtc = now;
            existingSession.IsCleanExit = isCleanExit;
            db.SessionTabs.RemoveRange(existingSession.Tabs);
        }

        foreach (var tab in tabs)
        {
            db.SessionTabs.Add(new SessionTabEntity
            {
                Id = tab.Id,
                SessionId = sessionId,
                WorkspaceId = tab.WorkspaceId ?? workspaceId,
                TabGroupId = tab.TabGroupId,
                Url = tab.Url,
                Title = tab.Title,
                SortOrder = tab.SortOrder,
                IsPinned = tab.IsPinned,
                IsActive = tab.IsActive
            });
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<SessionRecoveryInfo?> GetUncleanExitRecoveryAsync(string profileId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var sessionId = $"session-{profileId}";
        var session = await db.Sessions
            .AsNoTracking()
            .Include(s => s.Tabs)
            .FirstOrDefaultAsync(s => s.Id == sessionId, ct)
            .ConfigureAwait(false);

        if (session is null || session.IsCleanExit || session.Tabs.Count == 0)
        {
            return null;
        }

        var tabs = session.Tabs
            .OrderBy(t => t.SortOrder)
            .Select(t => new SessionTabSnapshot(
                t.Id,
                t.Url,
                t.Title,
                t.SortOrder,
                t.IsPinned,
                t.IsActive,
                t.TabGroupId,
                t.WorkspaceId))
            .ToList();

        return new SessionRecoveryInfo(session.Id, tabs, session.SavedUtc);
    }

    public async Task MarkCleanExitAsync(string profileId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var sessionId = $"session-{profileId}";
        var session = await db.Sessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct).ConfigureAwait(false);
        if (session is not null)
        {
            session.IsCleanExit = true;
            session.SavedUtc = DateTimeOffset.UtcNow.ToString("O");
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }
}
