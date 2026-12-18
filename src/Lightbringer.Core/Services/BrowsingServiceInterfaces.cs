using Lightbringer.Core.Engine;
using Lightbringer.Core.Entities;

namespace Lightbringer.Core.Services;

public sealed record SearchEnginePreset(string Id, string Name, string UrlTemplate);

public interface ISearchEngineService
{
    IReadOnlyList<SearchEnginePreset> GetBuiltInPresets();
    Task<SearchEnginePreset> GetActiveSearchEngineAsync(string profileId, CancellationToken ct = default);
    Task SetActiveSearchEngineAsync(string profileId, string presetId, string? customTemplate = null, CancellationToken ct = default);
}

public interface IBookmarkService
{
    Task<IReadOnlyList<BookmarkFolderEntity>> GetFoldersAsync(string profileId, CancellationToken ct = default);
    Task<BookmarkFolderEntity> CreateFolderAsync(string profileId, string name, string? parentId = null, CancellationToken ct = default);
    Task RenameFolderAsync(string folderId, string newName, CancellationToken ct = default);
    Task DeleteFolderAsync(string folderId, CancellationToken ct = default);

    Task<IReadOnlyList<BookmarkEntity>> GetBookmarksAsync(string profileId, string? folderId = null, CancellationToken ct = default);
    Task<IReadOnlyList<BookmarkEntity>> SearchBookmarksAsync(string profileId, string query, CancellationToken ct = default);
    Task<bool> IsBookmarkedAsync(string profileId, string url, CancellationToken ct = default);
    Task<BookmarkEntity> AddBookmarkAsync(string profileId, string title, string url, string? folderId = null, CancellationToken ct = default);
    Task UpdateBookmarkAsync(string bookmarkId, string title, string url, string? folderId = null, CancellationToken ct = default);
    Task DeleteBookmarkAsync(string bookmarkId, CancellationToken ct = default);
    Task RemoveByUrlAsync(string profileId, string url, CancellationToken ct = default);

    Task<string> ExportNetscapeHtmlAsync(string profileId, CancellationToken ct = default);
    Task<int> ImportNetscapeHtmlAsync(string profileId, string htmlContent, CancellationToken ct = default);
}

public interface IHistoryService
{
    Task RecordVisitAsync(string profileId, Uri uri, string title, bool isPrivate, CancellationToken ct = default);
    Task<IReadOnlyList<HistoryEntryEntity>> SearchHistoryAsync(
        string profileId,
        string? query = null,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        int limit = 200,
        CancellationToken ct = default);
    Task DeleteEntryAsync(long entryId, CancellationToken ct = default);
    Task DeleteRangeAsync(string profileId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default);
    Task ClearAllAsync(string profileId, CancellationToken ct = default);
}

public interface IDownloadManager
{
    Task<DownloadEntity> RegisterDownloadAsync(
        string profileId,
        Uri uri,
        string targetPath,
        long? totalBytes,
        bool isPrivate,
        CancellationToken ct = default);

    Task UpdateProgressAsync(
        string downloadId,
        long receivedBytes,
        long? totalBytes,
        DownloadState state,
        bool isPrivate,
        CancellationToken ct = default);

    Task<IReadOnlyList<DownloadEntity>> GetDownloadsAsync(string profileId, CancellationToken ct = default);
}
