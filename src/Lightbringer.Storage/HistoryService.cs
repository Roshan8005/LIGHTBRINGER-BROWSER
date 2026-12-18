using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

public sealed class HistoryService : IHistoryService
{
    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IBrowserPaths _paths;
    private readonly ISecureUriValidator _uriValidator;

    public HistoryService(
        IDbContextFactory<LightbringerDbContext> dbFactory,
        IBrowserPaths paths,
        ISecureUriValidator uriValidator)
    {
        _dbFactory = dbFactory;
        _paths = paths;
        _uriValidator = uriValidator;
    }

    public async Task RecordVisitAsync(string profileId, Uri uri, string title, bool isPrivate, CancellationToken ct = default)
    {
        if (isPrivate)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(uri);
        if (!_uriValidator.IsAllowedNavigationUri(uri) ||
            uri.Scheme.Equals("about", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await ProfileEnsureHelper.EnsureProfileExistsAsync(db, _paths, profileId, ct).ConfigureAwait(false);

        var now = DateTimeOffset.UtcNow.ToString("O");
        db.HistoryEntries.Add(new HistoryEntryEntity
        {
            ProfileId = profileId,
            Url = uri.AbsoluteUri,
            Title = string.IsNullOrWhiteSpace(title) ? uri.Host : title.Trim(),
            VisitedUtc = now,
            VisitCount = 1
        });

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<HistoryEntryEntity>> SearchHistoryAsync(
        string profileId,
        string? query = null,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        int limit = 200,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var q = db.HistoryEntries.AsNoTracking().Where(h => h.ProfileId == profileId);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLowerInvariant();
            q = q.Where(h => h.Url.ToLower().Contains(term) || h.Title.ToLower().Contains(term));
        }

        if (fromUtc.HasValue)
        {
            var fromStr = fromUtc.Value.ToString("O");
            q = q.Where(h => string.Compare(h.VisitedUtc, fromStr) >= 0);
        }

        if (toUtc.HasValue)
        {
            var toStr = toUtc.Value.ToString("O");
            q = q.Where(h => string.Compare(h.VisitedUtc, toStr) <= 0);
        }

        return await q
            .OrderByDescending(h => h.VisitedUtc)
            .Take(limit)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task DeleteEntryAsync(long entryId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var entry = await db.HistoryEntries.FirstOrDefaultAsync(h => h.Id == entryId, ct).ConfigureAwait(false);
        if (entry is not null)
        {
            db.HistoryEntries.Remove(entry);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task DeleteRangeAsync(string profileId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default)
    {
        var fromStr = fromUtc.ToString("O");
        var toStr = toUtc.ToString("O");

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var matches = await db.HistoryEntries
            .Where(h => h.ProfileId == profileId &&
                        string.Compare(h.VisitedUtc, fromStr) >= 0 &&
                        string.Compare(h.VisitedUtc, toStr) <= 0)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        if (matches.Count > 0)
        {
            db.HistoryEntries.RemoveRange(matches);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task ClearAllAsync(string profileId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var all = await db.HistoryEntries.Where(h => h.ProfileId == profileId).ToListAsync(ct).ConfigureAwait(false);
        if (all.Count > 0)
        {
            db.HistoryEntries.RemoveRange(all);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }
}
