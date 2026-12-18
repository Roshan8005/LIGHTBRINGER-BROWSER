using Lightbringer.Core.Engine;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

public sealed class DownloadService : IDownloadManager
{
    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IBrowserPaths _paths;

    public DownloadService(IDbContextFactory<LightbringerDbContext> dbFactory, IBrowserPaths paths)
    {
        _dbFactory = dbFactory;
        _paths = paths;
    }

    public async Task<DownloadEntity> RegisterDownloadAsync(
        string profileId,
        Uri uri,
        string targetPath,
        long? totalBytes,
        bool isPrivate,
        CancellationToken ct = default)
    {
        var entity = new DownloadEntity
        {
            Id = Guid.NewGuid().ToString("N"),
            ProfileId = profileId,
            Url = uri.AbsoluteUri,
            TargetPath = targetPath,
            TotalBytes = totalBytes,
            ReceivedBytes = 0,
            State = DownloadState.InProgress.ToString(),
            StartedUtc = DateTimeOffset.UtcNow.ToString("O")
        };

        if (isPrivate)
        {
            return entity;
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await ProfileEnsureHelper.EnsureProfileExistsAsync(db, _paths, profileId, ct).ConfigureAwait(false);
        db.Downloads.Add(entity);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entity;
    }

    public async Task UpdateProgressAsync(
        string downloadId,
        long receivedBytes,
        long? totalBytes,
        DownloadState state,
        bool isPrivate,
        CancellationToken ct = default)
    {
        if (isPrivate)
        {
            return;
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var entity = await db.Downloads.FirstOrDefaultAsync(d => d.Id == downloadId, ct).ConfigureAwait(false);
        if (entity is null)
        {
            return;
        }

        entity.ReceivedBytes = receivedBytes;
        entity.TotalBytes = totalBytes ?? entity.TotalBytes;
        entity.State = state.ToString();
        if (state is DownloadState.Completed or DownloadState.Cancelled or DownloadState.Interrupted)
        {
            entity.CompletedUtc ??= DateTimeOffset.UtcNow.ToString("O");
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DownloadEntity>> GetDownloadsAsync(string profileId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.Downloads
            .AsNoTracking()
            .Where(d => d.ProfileId == profileId)
            .OrderByDescending(d => d.StartedUtc)
            .Take(200)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }
}
