using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

/// <summary>
/// Manages isolated browser profiles, their unique WebView2 UserDataFolders, and safe deletion/recovery.
/// </summary>
public sealed class ProfileService : IProfileService
{
    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IBrowserPaths _paths;

    public ProfileService(IDbContextFactory<LightbringerDbContext> dbFactory, IBrowserPaths paths)
    {
        _dbFactory = dbFactory;
        _paths = paths;
    }

    public async Task<ProfileEntity> EnsureDefaultProfileAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var existingDefault = await db.Profiles
            .OrderByDescending(p => p.IsDefault)
            .ThenBy(p => p.CreatedUtc)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        if (existingDefault is not null)
        {
            EnsureProfileFolderHealthy(existingDefault);
            return existingDefault;
        }

        var now = DateTimeOffset.UtcNow.ToString("O");
        var dataFolder = _paths.GetProfileUserDataFolder("default");
        Directory.CreateDirectory(dataFolder);

        var profile = new ProfileEntity
        {
            Id = "default",
            Name = "Default",
            Icon = "globe",
            AccentColor = "#0f2b4c",
            DataFolder = dataFolder,
            IsDefault = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };
        db.Profiles.Add(profile);
        db.Workspaces.Add(new WorkspaceEntity
        {
            Id = "default-ws",
            ProfileId = profile.Id,
            Name = "Default Workspace",
            SortOrder = 0,
            CreatedUtc = now
        });
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return profile;
    }

    public async Task<IReadOnlyList<ProfileEntity>> GetProfilesAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.Profiles
            .AsNoTracking()
            .OrderByDescending(p => p.IsDefault)
            .ThenBy(p => p.CreatedUtc)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<ProfileEntity?> GetProfileAsync(string profileId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.Profiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == profileId, ct)
            .ConfigureAwait(false);
    }

    public async Task<ProfileEntity> CreateProfileAsync(string name, string icon = "globe", string accentColor = "#0f2b4c", CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var profileId = $"prof-{Guid.NewGuid().ToString("N")[..8]}";
        var dataFolder = _paths.GetProfileUserDataFolder(profileId);
        Directory.CreateDirectory(dataFolder);

        var now = DateTimeOffset.UtcNow.ToString("O");
        var profile = new ProfileEntity
        {
            Id = profileId,
            Name = name.Trim(),
            Icon = string.IsNullOrWhiteSpace(icon) ? "globe" : icon.Trim(),
            AccentColor = string.IsNullOrWhiteSpace(accentColor) ? "#0f2b4c" : accentColor.Trim(),
            DataFolder = dataFolder,
            IsDefault = false,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        db.Profiles.Add(profile);
        db.Workspaces.Add(new WorkspaceEntity
        {
            Id = $"ws-{profileId}",
            ProfileId = profileId,
            Name = "Default Workspace",
            SortOrder = 0,
            CreatedUtc = now
        });
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return profile;
    }

    public async Task UpdateProfileAsync(string profileId, string name, string icon, string accentColor, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var profile = await db.Profiles.FirstOrDefaultAsync(p => p.Id == profileId, ct).ConfigureAwait(false);
        if (profile is null)
        {
            return;
        }

        profile.Name = name.Trim();
        profile.Icon = string.IsNullOrWhiteSpace(icon) ? profile.Icon : icon.Trim();
        profile.AccentColor = string.IsNullOrWhiteSpace(accentColor) ? profile.AccentColor : accentColor.Trim();
        profile.UpdatedUtc = DateTimeOffset.UtcNow.ToString("O");
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task SetDefaultProfileAsync(string profileId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var all = await db.Profiles.ToListAsync(ct).ConfigureAwait(false);
        if (!all.Any(p => p.Id == profileId))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow.ToString("O");
        foreach (var p in all)
        {
            p.IsDefault = p.Id == profileId;
            p.UpdatedUtc = now;
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task DeleteProfileAsync(string profileId, bool deleteDiskData = false, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var all = await db.Profiles.ToListAsync(ct).ConfigureAwait(false);
        if (all.Count <= 1)
        {
            throw new InvalidOperationException("Cannot delete the last remaining profile.");
        }

        var target = all.FirstOrDefault(p => p.Id == profileId);
        if (target is null)
        {
            return;
        }

        var wasDefault = target.IsDefault;
        var dataFolder = target.DataFolder;
        db.Profiles.Remove(target);

        if (wasDefault)
        {
            var nextDefault = all.First(p => p.Id != profileId);
            nextDefault.IsDefault = true;
            nextDefault.UpdatedUtc = DateTimeOffset.UtcNow.ToString("O");
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        if (deleteDiskData && !string.IsNullOrWhiteSpace(dataFolder))
        {
            var profileRoot = Path.GetDirectoryName(dataFolder);
            if (!string.IsNullOrWhiteSpace(profileRoot) && Directory.Exists(profileRoot))
            {
                try
                {
                    Directory.Delete(profileRoot, recursive: true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // Best-effort if WebView2 still holds transient handles.
                }
            }
        }
    }

    public void EnsureProfileFolderHealthy(ProfileEntity profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (string.IsNullOrWhiteSpace(profile.DataFolder))
        {
            return;
        }

        Directory.CreateDirectory(profile.DataFolder);
    }
}
