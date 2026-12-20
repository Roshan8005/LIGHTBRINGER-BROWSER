using System.Text.Json;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Admin;

/// <summary>
/// Manages daily tasks in SQLite and exports the read-only homepage tasks-feed.json.
/// </summary>
public sealed class DailyTaskAdminService : IDailyTaskAdminService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IBrowserPaths _browserPaths;
    private readonly ISecureUriValidator _uriValidator;
    private readonly IAuditLogger _auditLogger;
    private readonly IAdminAuthService _authService;

    public DailyTaskAdminService(
        IDbContextFactory<LightbringerDbContext> dbFactory,
        IBrowserPaths browserPaths,
        ISecureUriValidator uriValidator,
        IAuditLogger auditLogger,
        IAdminAuthService authService)
    {
        _dbFactory = dbFactory;
        _browserPaths = browserPaths;
        _uriValidator = uriValidator;
        _auditLogger = auditLogger;
        _authService = authService;
    }

    public async Task EnsureSeededAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        if (await db.DailyTasks.AnyAsync(ct).ConfigureAwait(false))
        {
            return;
        }

        var today = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd");
        var now = DateTimeOffset.UtcNow.ToString("O");

        var defaults = new DailyTaskEntity[]
        {
            new() { Id = "task-1", SortOrder = 1, Title = "Explore Lightbringer Global", Description = "Read the Our Vision overview to see the planned global ecosystem.", PointsLabel = "+10 LBG", Platform = "General", TargetUrl = null, RefreshDate = today, IsEnabled = true, UpdatedUtc = now },
            new() { Id = "task-2", SortOrder = 2, Title = "Create a Second Profile", Description = "Open Profiles in the toolbar to test isolated cookies & storage.", PointsLabel = "+15 LBG", Platform = "General", TargetUrl = null, RefreshDate = today, IsEnabled = true, UpdatedUtc = now },
            new() { Id = "task-3", SortOrder = 3, Title = "Try 2-Pane Split-Screen", Description = "Click the Split-Screen button in the toolbar to view two tabs side-by-side.", PointsLabel = "+15 LBG", Platform = "General", TargetUrl = null, RefreshDate = today, IsEnabled = true, UpdatedUtc = now },
            new() { Id = "task-4", SortOrder = 4, Title = "Connect Your YouTube Channel", Description = "Save your public YouTube link in the Platforms tab for upcoming creator tasks.", PointsLabel = "+15 LBG", Platform = "YouTube", TargetUrl = "https://www.youtube.com", RefreshDate = today, IsEnabled = true, UpdatedUtc = now },
            new() { Id = "task-5", SortOrder = 5, Title = "Connect Facebook Community", Description = "Link your public Facebook page/profile in Platforms.", PointsLabel = "+10 LBG", Platform = "Facebook", TargetUrl = "https://www.facebook.com", RefreshDate = today, IsEnabled = true, UpdatedUtc = now },
            new() { Id = "task-6", SortOrder = 6, Title = "Connect Instagram Handle", Description = "Link your public Instagram profile in Platforms.", PointsLabel = "+10 LBG", Platform = "Instagram", TargetUrl = "https://www.instagram.com", RefreshDate = today, IsEnabled = true, UpdatedUtc = now },
            new() { Id = "task-7", SortOrder = 7, Title = "Join Telegram Ecosystem", Description = "Connect your public Telegram handle/channel in Platforms.", PointsLabel = "+10 LBG", Platform = "Telegram", TargetUrl = "https://t.me", RefreshDate = today, IsEnabled = true, UpdatedUtc = now },
            new() { Id = "task-8", SortOrder = 8, Title = "Link WhatsApp Channel", Description = "Connect your public WhatsApp channel/link in Platforms.", PointsLabel = "+10 LBG", Platform = "WhatsApp", TargetUrl = "https://www.whatsapp.com", RefreshDate = today, IsEnabled = true, UpdatedUtc = now },
            new() { Id = "task-9", SortOrder = 9, Title = "Star & Share Feedback on GitHub", Description = "Visit the official Apache-2.0 repository and suggest Phase 2/3 ideas.", PointsLabel = "+20 LBG", Platform = "General", TargetUrl = "https://github.com/Roshan8005/LIGHTBRINGER-BROWSER", RefreshDate = today, IsEnabled = true, UpdatedUtc = now },
            new() { Id = "task-10", SortOrder = 10, Title = "Daily Check-In Bonus", Description = "Complete your daily preview check-in on Lightbringer Browser v1.0.", PointsLabel = "+25 LBG", Platform = "General", TargetUrl = null, RefreshDate = today, IsEnabled = true, UpdatedUtc = now }
        };

        db.DailyTasks.AddRange(defaults);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await ExportTasksFeedAsync(null, ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DailyTaskEntity>> GetAllTasksAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.DailyTasks
            .AsNoTracking()
            .OrderBy(t => t.SortOrder)
            .ThenBy(t => t.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task SaveTaskAsync(DailyTaskEntity task, string actor = "admin", CancellationToken ct = default)
    {
        EnsureAdminSession();
        ArgumentNullException.ThrowIfNull(task);
        ArgumentException.ThrowIfNullOrWhiteSpace(task.Title);

        var validatedUrl = ValidateHttpsUrlOrNull(task.TargetUrl);
        var now = DateTimeOffset.UtcNow.ToString("O");
        var refreshDate = string.IsNullOrWhiteSpace(task.RefreshDate)
            ? DateTimeOffset.UtcNow.ToString("yyyy-MM-dd")
            : task.RefreshDate.Trim();

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var id = string.IsNullOrWhiteSpace(task.Id) ? $"task-{Guid.NewGuid():N}" : task.Id.Trim();
        var existing = await db.DailyTasks.FirstOrDefaultAsync(t => t.Id == id, ct).ConfigureAwait(false);

        if (existing is null)
        {
            var maxOrder = await db.DailyTasks.Select(t => (int?)t.SortOrder).MaxAsync(ct).ConfigureAwait(false) ?? 0;
            db.DailyTasks.Add(new DailyTaskEntity
            {
                Id = id,
                Title = task.Title.Trim(),
                Description = task.Description?.Trim() ?? string.Empty,
                PointsLabel = string.IsNullOrWhiteSpace(task.PointsLabel) ? "+10 LBG" : task.PointsLabel.Trim(),
                Platform = string.IsNullOrWhiteSpace(task.Platform) ? "General" : task.Platform.Trim(),
                TargetUrl = validatedUrl,
                RefreshDate = refreshDate,
                IsEnabled = task.IsEnabled,
                SortOrder = task.SortOrder > 0 ? task.SortOrder : maxOrder + 1,
                UpdatedUtc = now
            });
        }
        else
        {
            existing.Title = task.Title.Trim();
            existing.Description = task.Description?.Trim() ?? string.Empty;
            existing.PointsLabel = string.IsNullOrWhiteSpace(task.PointsLabel) ? "+10 LBG" : task.PointsLabel.Trim();
            existing.Platform = string.IsNullOrWhiteSpace(task.Platform) ? "General" : task.Platform.Trim();
            existing.TargetUrl = validatedUrl;
            existing.RefreshDate = refreshDate;
            existing.IsEnabled = task.IsEnabled;
            existing.SortOrder = task.SortOrder;
            existing.UpdatedUtc = now;
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await ExportTasksFeedAsync(null, ct).ConfigureAwait(false);
        await _auditLogger.LogAsync(actor, "admin.task_changed", id, JsonSerializer.Serialize(new { action = existing is null ? "created" : "updated", enabled = task.IsEnabled }), ct).ConfigureAwait(false);
    }

    public async Task DeleteTaskAsync(string taskId, string actor = "admin", CancellationToken ct = default)
    {
        EnsureAdminSession();
        ArgumentException.ThrowIfNullOrWhiteSpace(taskId);
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var existing = await db.DailyTasks.FirstOrDefaultAsync(t => t.Id == taskId, ct).ConfigureAwait(false);
        if (existing is null)
        {
            return;
        }

        db.DailyTasks.Remove(existing);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await ExportTasksFeedAsync(null, ct).ConfigureAwait(false);
        await _auditLogger.LogAsync(actor, "admin.task_changed", taskId, JsonSerializer.Serialize(new { action = "deleted" }), ct).ConfigureAwait(false);
    }

    public async Task MoveTaskAsync(string taskId, int delta, string actor = "admin", CancellationToken ct = default)
    {
        EnsureAdminSession();
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var all = await db.DailyTasks.OrderBy(t => t.SortOrder).ThenBy(t => t.Id).ToListAsync(ct).ConfigureAwait(false);
        var index = all.FindIndex(t => t.Id == taskId);
        if (index < 0)
        {
            return;
        }

        var newIndex = Math.Clamp(index + delta, 0, all.Count - 1);
        if (newIndex == index)
        {
            return;
        }

        var item = all[index];
        all.RemoveAt(index);
        all.Insert(newIndex, item);

        var now = DateTimeOffset.UtcNow.ToString("O");
        for (var i = 0; i < all.Count; i++)
        {
            all[i].SortOrder = i + 1;
            all[i].UpdatedUtc = now;
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await ExportTasksFeedAsync(null, ct).ConfigureAwait(false);
        await _auditLogger.LogAsync(actor, "admin.task_changed", taskId, JsonSerializer.Serialize(new { action = "reordered", sortOrder = newIndex + 1 }), ct).ConfigureAwait(false);
    }

    public async Task<string> ExportTasksFeedAsync(string? targetPath = null, CancellationToken ct = default)
    {
        var tasks = await GetAllTasksAsync(ct).ConfigureAwait(false);
        var outputPath = string.IsNullOrWhiteSpace(targetPath)
            ? Path.Combine(_browserPaths.HomepageDataDirectory, "tasks-feed.json")
            : targetPath;

        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var payload = new
        {
            generatedUtc = DateTimeOffset.UtcNow.ToString("O"),
            source = "LightbringerControlCenterAdmin",
            tasks = tasks.Select(t => new
            {
                id = t.Id,
                order = t.SortOrder,
                title = t.Title,
                description = t.Description,
                category = t.Platform.Equals("General", StringComparison.OrdinalIgnoreCase) ? "Explore" : "Connect",
                platform = t.Platform.ToLowerInvariant(),
                refreshDate = t.RefreshDate,
                pointsLabel = t.PointsLabel,
                rewardPoints = ParsePoints(t.PointsLabel),
                targetUrl = t.TargetUrl,
                verificationType = string.IsNullOrWhiteSpace(t.TargetUrl) ? "manual_preview" : "link_visit",
                enabled = t.IsEnabled
            })
        };

        var json = JsonSerializer.Serialize(payload, JsonOptions);
        await File.WriteAllTextAsync(outputPath, json, ct).ConfigureAwait(false);
        return outputPath;
    }

    private string? ValidateHttpsUrlOrNull(string? rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return null;
        }

        if (!Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out var uri) ||
            !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
            !_uriValidator.IsAllowedNavigationUri(uri))
        {
            throw new ArgumentException("Task Target URL must be a valid https:// URL.");
        }

        return uri.AbsoluteUri;
    }

    private static int ParsePoints(string label)
    {
        var digits = new string((label ?? string.Empty).Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out var val) ? val : 10;
    }

    private void EnsureAdminSession()
    {
        if (!_authService.TryTouchActivity())
        {
            throw new UnauthorizedAccessException("Admin session is locked or expired.");
        }
    }
}

/// <summary>
/// Manages browser update notices and announcements in SQLite with JSON export.
/// </summary>
public sealed class AdminAnnouncementService : IAdminAnnouncementService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IBrowserPaths _browserPaths;
    private readonly ISecureUriValidator _uriValidator;
    private readonly IAuditLogger _auditLogger;
    private readonly IAdminAuthService _authService;

    public AdminAnnouncementService(
        IDbContextFactory<LightbringerDbContext> dbFactory,
        IBrowserPaths browserPaths,
        ISecureUriValidator uriValidator,
        IAuditLogger auditLogger,
        IAdminAuthService authService)
    {
        _dbFactory = dbFactory;
        _browserPaths = browserPaths;
        _uriValidator = uriValidator;
        _auditLogger = auditLogger;
        _authService = authService;
    }

    public async Task<IReadOnlyList<AdminAnnouncementEntity>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.AdminAnnouncements
            .AsNoTracking()
            .OrderByDescending(a => a.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task SaveAnnouncementAsync(AdminAnnouncementEntity announcement, string actor = "admin", CancellationToken ct = default)
    {
        EnsureAdminSession();
        ArgumentNullException.ThrowIfNull(announcement);
        ArgumentException.ThrowIfNullOrWhiteSpace(announcement.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(announcement.Message);

        string? validatedLink = null;
        if (!string.IsNullOrWhiteSpace(announcement.LinkUrl))
        {
            if (!Uri.TryCreate(announcement.LinkUrl.Trim(), UriKind.Absolute, out var uri) ||
                !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                !_uriValidator.IsAllowedNavigationUri(uri))
            {
                throw new ArgumentException("Announcement Link URL must be a valid https:// URL.");
            }

            validatedLink = uri.AbsoluteUri;
        }

        var now = DateTimeOffset.UtcNow.ToString("O");
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

        if (announcement.Id <= 0)
        {
            var entity = new AdminAnnouncementEntity
            {
                Title = announcement.Title.Trim(),
                Message = announcement.Message.Trim(),
                VersionTag = string.IsNullOrWhiteSpace(announcement.VersionTag) ? "1.0.0" : announcement.VersionTag.Trim(),
                LinkUrl = validatedLink,
                IsActive = announcement.IsActive,
                CreatedUtc = now
            };
            db.AdminAnnouncements.Add(entity);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await _auditLogger.LogAsync(actor, "admin.announcement_changed", entity.Id.ToString(), JsonSerializer.Serialize(new { action = "created", versionTag = entity.VersionTag }), ct).ConfigureAwait(false);
        }
        else
        {
            var existing = await db.AdminAnnouncements.FirstOrDefaultAsync(a => a.Id == announcement.Id, ct).ConfigureAwait(false);
            if (existing is not null)
            {
                existing.Title = announcement.Title.Trim();
                existing.Message = announcement.Message.Trim();
                existing.VersionTag = string.IsNullOrWhiteSpace(announcement.VersionTag) ? "1.0.0" : announcement.VersionTag.Trim();
                existing.LinkUrl = validatedLink;
                existing.IsActive = announcement.IsActive;
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await _auditLogger.LogAsync(actor, "admin.announcement_changed", existing.Id.ToString(), JsonSerializer.Serialize(new { action = "updated", active = existing.IsActive }), ct).ConfigureAwait(false);
            }
        }
    }

    public async Task DeleteAnnouncementAsync(long id, string actor = "admin", CancellationToken ct = default)
    {
        EnsureAdminSession();
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var existing = await db.AdminAnnouncements.FirstOrDefaultAsync(a => a.Id == id, ct).ConfigureAwait(false);
        if (existing is null)
        {
            return;
        }

        db.AdminAnnouncements.Remove(existing);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await _auditLogger.LogAsync(actor, "admin.announcement_changed", id.ToString(), JsonSerializer.Serialize(new { action = "deleted" }), ct).ConfigureAwait(false);
    }

    private void EnsureAdminSession()
    {
        if (!_authService.TryTouchActivity())
        {
            throw new UnauthorizedAccessException("Admin session is locked or expired.");
        }
    }

    public async Task<string> ExportAnnouncementsFeedAsync(string? targetPath = null, CancellationToken ct = default)
    {
        var all = await GetAllAsync(ct).ConfigureAwait(false);
        var outputPath = string.IsNullOrWhiteSpace(targetPath)
            ? Path.Combine(_browserPaths.HomepageDataDirectory, "updates-feed.json")
            : targetPath;

        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var payload = new
        {
            generatedUtc = DateTimeOffset.UtcNow.ToString("O"),
            announcements = all.Where(a => a.IsActive).Select(a => new
            {
                id = a.Id,
                title = a.Title,
                message = a.Message,
                versionTag = a.VersionTag,
                linkUrl = a.LinkUrl,
                createdUtc = a.CreatedUtc
            })
        };

        await File.WriteAllTextAsync(outputPath, JsonSerializer.Serialize(payload, JsonOptions), ct).ConfigureAwait(false);
        return outputPath;
    }
}
