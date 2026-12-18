using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

public sealed partial class BookmarkService : IBookmarkService
{
    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IBrowserPaths _paths;
    private readonly ISecureUriValidator _uriValidator;

    public BookmarkService(
        IDbContextFactory<LightbringerDbContext> dbFactory,
        IBrowserPaths paths,
        ISecureUriValidator uriValidator)
    {
        _dbFactory = dbFactory;
        _paths = paths;
        _uriValidator = uriValidator;
    }

    public async Task<IReadOnlyList<BookmarkFolderEntity>> GetFoldersAsync(string profileId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.BookmarkFolders
            .AsNoTracking()
            .Where(f => f.ProfileId == profileId)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<BookmarkFolderEntity> CreateFolderAsync(string profileId, string name, string? parentId = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await ProfileEnsureHelper.EnsureProfileExistsAsync(db, _paths, profileId, ct).ConfigureAwait(false);

        var folder = new BookmarkFolderEntity
        {
            Id = Guid.NewGuid().ToString("N"),
            ProfileId = profileId,
            ParentId = parentId,
            Name = name.Trim(),
            SortOrder = 0
        };
        db.BookmarkFolders.Add(folder);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return folder;
    }

    public async Task RenameFolderAsync(string folderId, string newName, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var folder = await db.BookmarkFolders.FirstOrDefaultAsync(f => f.Id == folderId, ct).ConfigureAwait(false);
        if (folder is not null)
        {
            folder.Name = newName.Trim();
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task DeleteFolderAsync(string folderId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var folder = await db.BookmarkFolders.FirstOrDefaultAsync(f => f.Id == folderId, ct).ConfigureAwait(false);
        if (folder is not null)
        {
            db.BookmarkFolders.Remove(folder);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyList<BookmarkEntity>> GetBookmarksAsync(string profileId, string? folderId = null, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var query = db.Bookmarks.AsNoTracking().Where(b => b.ProfileId == profileId);
        if (folderId is not null)
        {
            query = query.Where(b => b.FolderId == folderId);
        }

        return await query
            .OrderBy(b => b.SortOrder)
            .ThenByDescending(b => b.CreatedUtc)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<BookmarkEntity>> SearchBookmarksAsync(string profileId, string query, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var normalized = (query ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalized))
        {
            return await GetBookmarksAsync(profileId, null, ct).ConfigureAwait(false);
        }

        return await db.Bookmarks
            .AsNoTracking()
            .Where(b => b.ProfileId == profileId &&
                        (b.Title.ToLower().Contains(normalized) || b.Url.ToLower().Contains(normalized)))
            .OrderBy(b => b.SortOrder)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<bool> IsBookmarkedAsync(string profileId, string url, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.Bookmarks
            .AsNoTracking()
            .AnyAsync(b => b.ProfileId == profileId && b.Url == url, ct)
            .ConfigureAwait(false);
    }

    public async Task<BookmarkEntity> AddBookmarkAsync(string profileId, string title, string url, string? folderId = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed) || !_uriValidator.IsAllowedNavigationUri(parsed))
        {
            throw new ArgumentException("Invalid or disallowed bookmark URL.", nameof(url));
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await ProfileEnsureHelper.EnsureProfileExistsAsync(db, _paths, profileId, ct).ConfigureAwait(false);

        var entity = new BookmarkEntity
        {
            Id = Guid.NewGuid().ToString("N"),
            ProfileId = profileId,
            FolderId = folderId,
            Title = string.IsNullOrWhiteSpace(title) ? parsed.Host : title.Trim(),
            Url = parsed.AbsoluteUri,
            SortOrder = 0,
            CreatedUtc = DateTimeOffset.UtcNow.ToString("O")
        };

        db.Bookmarks.Add(entity);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entity;
    }

    public async Task UpdateBookmarkAsync(string bookmarkId, string title, string url, string? folderId = null, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed) || !_uriValidator.IsAllowedNavigationUri(parsed))
        {
            throw new ArgumentException("Invalid or disallowed bookmark URL.", nameof(url));
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var entity = await db.Bookmarks.FirstOrDefaultAsync(b => b.Id == bookmarkId, ct).ConfigureAwait(false);
        if (entity is not null)
        {
            entity.Title = string.IsNullOrWhiteSpace(title) ? parsed.Host : title.Trim();
            entity.Url = parsed.AbsoluteUri;
            entity.FolderId = folderId;
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task DeleteBookmarkAsync(string bookmarkId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var entity = await db.Bookmarks.FirstOrDefaultAsync(b => b.Id == bookmarkId, ct).ConfigureAwait(false);
        if (entity is not null)
        {
            db.Bookmarks.Remove(entity);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task RemoveByUrlAsync(string profileId, string url, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var matches = await db.Bookmarks
            .Where(b => b.ProfileId == profileId && b.Url == url)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        if (matches.Count > 0)
        {
            db.Bookmarks.RemoveRange(matches);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task<string> ExportNetscapeHtmlAsync(string profileId, CancellationToken ct = default)
    {
        var folders = await GetFoldersAsync(profileId, ct).ConfigureAwait(false);
        var bookmarks = await GetBookmarksAsync(profileId, null, ct).ConfigureAwait(false);

        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE NETSCAPE-Bookmark-file-1>");
        sb.AppendLine("<META HTTP-EQUIV=\"Content-Type\" CONTENT=\"text/html; charset=UTF-8\">");
        sb.AppendLine("<TITLE>Bookmarks</TITLE>");
        sb.AppendLine("<H1>Bookmarks</H1>");
        sb.AppendLine("<DL><p>");

        foreach (var rootBookmark in bookmarks.Where(b => b.FolderId is null))
        {
            AppendBookmarkLine(sb, rootBookmark, "    ");
        }

        var folderLookup = folders.ToLookup(f => f.ParentId);
        var bookmarkLookup = bookmarks.Where(b => b.FolderId is not null).ToLookup(b => b.FolderId!);

        foreach (var rootFolder in folderLookup[null])
        {
            AppendFolderRecursive(sb, rootFolder, folderLookup, bookmarkLookup, "    ");
        }

        sb.AppendLine("</DL><p>");
        return sb.ToString();
    }

    public async Task<int> ImportNetscapeHtmlAsync(string profileId, string htmlContent, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        if (string.IsNullOrWhiteSpace(htmlContent))
        {
            return 0;
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await ProfileEnsureHelper.EnsureProfileExistsAsync(db, _paths, profileId, ct).ConfigureAwait(false);

        var folderStack = new Stack<string?>();
        folderStack.Push(null);
        var importedCount = 0;

        foreach (var rawLine in htmlContent.Split('\n'))
        {
            var line = rawLine.Trim();
            var folderMatch = FolderRegex().Match(line);
            if (folderMatch.Success)
            {
                var folderName = WebUtility.HtmlDecode(folderMatch.Groups[1].Value).Trim();
                if (!string.IsNullOrEmpty(folderName))
                {
                    var folder = new BookmarkFolderEntity
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        ProfileId = profileId,
                        ParentId = folderStack.Peek(),
                        Name = folderName
                    };
                    db.BookmarkFolders.Add(folder);
                    folderStack.Push(folder.Id);
                    continue;
                }
            }

            if (line.StartsWith("</DL>", StringComparison.OrdinalIgnoreCase) && folderStack.Count > 1)
            {
                folderStack.Pop();
                continue;
            }

            var linkMatch = LinkRegex().Match(line);
            if (linkMatch.Success)
            {
                var rawUrl = WebUtility.HtmlDecode(linkMatch.Groups[1].Value).Trim();
                var rawTitle = WebUtility.HtmlDecode(linkMatch.Groups[2].Value).Trim();

                if (Uri.TryCreate(rawUrl, UriKind.Absolute, out var uri) &&
                    _uriValidator.IsAllowedNavigationUri(uri) &&
                    !uri.Scheme.Equals("about", StringComparison.OrdinalIgnoreCase))
                {
                    db.Bookmarks.Add(new BookmarkEntity
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        ProfileId = profileId,
                        FolderId = folderStack.Peek(),
                        Title = string.IsNullOrWhiteSpace(rawTitle) ? uri.Host : rawTitle,
                        Url = uri.AbsoluteUri,
                        CreatedUtc = DateTimeOffset.UtcNow.ToString("O")
                    });
                    importedCount++;
                }
            }
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return importedCount;
    }

    private static void AppendFolderRecursive(
        StringBuilder sb,
        BookmarkFolderEntity folder,
        ILookup<string?, BookmarkFolderEntity> folderLookup,
        ILookup<string, BookmarkEntity> bookmarkLookup,
        string indent)
    {
        sb.Append(indent).Append("<DT><H3>").Append(WebUtility.HtmlEncode(folder.Name)).AppendLine("</H3>");
        sb.Append(indent).AppendLine("<DL><p>");

        var childIndent = indent + "    ";
        foreach (var bm in bookmarkLookup[folder.Id])
        {
            AppendBookmarkLine(sb, bm, childIndent);
        }

        foreach (var childFolder in folderLookup[folder.Id])
        {
            AppendFolderRecursive(sb, childFolder, folderLookup, bookmarkLookup, childIndent);
        }

        sb.Append(indent).AppendLine("</DL><p>");
    }

    private static void AppendBookmarkLine(StringBuilder sb, BookmarkEntity bm, string indent)
    {
        sb.Append(indent)
          .Append("<DT><A HREF=\"")
          .Append(WebUtility.HtmlEncode(bm.Url))
          .Append("\">")
          .Append(WebUtility.HtmlEncode(bm.Title))
          .AppendLine("</A>");
    }

    [GeneratedRegex(@"<DT><H3[^>]*>(.*?)</H3>", RegexOptions.IgnoreCase)]
    private static partial Regex FolderRegex();

    [GeneratedRegex(@"<DT><A\s+HREF=""([^""]+)""[^>]*>(.*?)</A>", RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();
}
