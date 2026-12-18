using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

/// <summary>
/// Selectively clears browsing data scoped strictly to a single profile.
/// </summary>
public sealed class ClearBrowsingDataService : IClearBrowsingDataService
{
    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;

    public ClearBrowsingDataService(IDbContextFactory<LightbringerDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task ClearAsync(string profileId, ClearBrowsingDataOptions options, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentNullException.ThrowIfNull(options);

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

        if (options.ClearHistory)
        {
            var history = await db.HistoryEntries.Where(h => h.ProfileId == profileId).ToListAsync(ct).ConfigureAwait(false);
            if (history.Count > 0) db.HistoryEntries.RemoveRange(history);
        }

        if (options.ClearDownloadsHistory)
        {
            var downloads = await db.Downloads.Where(d => d.ProfileId == profileId).ToListAsync(ct).ConfigureAwait(false);
            if (downloads.Count > 0) db.Downloads.RemoveRange(downloads);
        }

        if (options.ClearSitePermissions)
        {
            var perms = await db.Permissions.Where(p => p.ProfileId == profileId).ToListAsync(ct).ConfigureAwait(false);
            if (perms.Count > 0) db.Permissions.RemoveRange(perms);
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
