using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Admin;

/// <summary>
/// Safely fetches the remote Daily Tasks JSON feed over HTTPS with strict size, timeout,
/// schema, and URI validation. Falls back silently to local tasks on any failure.
/// </summary>
public sealed class DailyTaskFeedService : IDailyTaskFeedService
{
    public const int MaxPayloadBytes = 256 * 1024;
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;
    private readonly IDailyTaskAdminService _taskAdminService;
    private readonly ISecureUriValidator _uriValidator;
    private readonly LightbringerDefaults _defaults;
    private readonly HttpClient _httpClient;

    public DailyTaskFeedService(
        IDbContextFactory<LightbringerDbContext> dbFactory,
        IDailyTaskAdminService taskAdminService,
        ISecureUriValidator uriValidator,
        LightbringerDefaults defaults,
        HttpClient? httpClient = null)
    {
        _dbFactory = dbFactory;
        _taskAdminService = taskAdminService;
        _uriValidator = uriValidator;
        _defaults = defaults;
        _httpClient = httpClient ?? new HttpClient { Timeout = RequestTimeout };
    }

    public async Task<bool> RefreshFeedAsync(CancellationToken ct = default)
    {
        try
        {
            if (!Uri.TryCreate(_defaults.TasksFeedUrl, UriKind.Absolute, out var feedUri) ||
                !feedUri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                !_uriValidator.IsAllowedNavigationUri(feedUri))
            {
                return false;
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(RequestTimeout);

            using var response = await _httpClient.GetAsync(feedUri, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            if (response.Content.Headers.ContentLength is > MaxPayloadBytes)
            {
                return false;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cts.Token).ConfigureAwait(false);
            var json = await ReadCappedStringAsync(stream, MaxPayloadBytes, cts.Token).ConfigureAwait(false);
            if (json is null)
            {
                return false;
            }

            return await TryApplyFeedJsonAsync(json, cts.Token).ConfigureAwait(false);
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> TryApplyFeedJsonAsync(string json, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(json) || Encoding.UTF8.GetByteCount(json) > MaxPayloadBytes)
        {
            return false;
        }

        RemoteTasksFeed? feed;
        try
        {
            feed = JsonSerializer.Deserialize<RemoteTasksFeed>(json, JsonOptions);
        }
        catch
        {
            return false;
        }

        if (feed?.Tasks is null || feed.Tasks.Count == 0 || feed.Tasks.Count > 50)
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow.ToString("O");
        var today = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd");
        var validated = new List<DailyTaskEntity>(feed.Tasks.Count);

        foreach (var item in feed.Tasks)
        {
            if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.Title))
            {
                return false;
            }

            string? safeUrl = null;
            if (!string.IsNullOrWhiteSpace(item.TargetUrl))
            {
                if (!Uri.TryCreate(item.TargetUrl.Trim(), UriKind.Absolute, out var uri) ||
                    !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                    !_uriValidator.IsAllowedNavigationUri(uri))
                {
                    return false;
                }

                safeUrl = uri.AbsoluteUri;
            }

            validated.Add(new DailyTaskEntity
            {
                Id = item.Id.Trim(),
                SortOrder = item.Order > 0 ? item.Order : validated.Count + 1,
                Title = item.Title.Trim(),
                Description = item.Description?.Trim() ?? string.Empty,
                PointsLabel = string.IsNullOrWhiteSpace(item.PointsLabel) ? "+10 LBG" : item.PointsLabel.Trim(),
                Platform = string.IsNullOrWhiteSpace(item.Platform) ? "General" : item.Platform.Trim(),
                TargetUrl = safeUrl,
                RefreshDate = string.IsNullOrWhiteSpace(item.RefreshDate) ? today : item.RefreshDate.Trim(),
                IsEnabled = item.Enabled ?? true,
                UpdatedUtc = now
            });
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var existing = await db.DailyTasks.ToListAsync(ct).ConfigureAwait(false);
        db.DailyTasks.RemoveRange(existing);
        db.DailyTasks.AddRange(validated);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await _taskAdminService.ExportTasksFeedAsync(null, ct).ConfigureAwait(false);
        return true;
    }

    private static async Task<string?> ReadCappedStringAsync(Stream stream, int maxBytes, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        var buffer = new byte[8192];
        var total = 0;

        while (true)
        {
            var read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            total += read;
            if (total > maxBytes)
            {
                return null;
            }

            ms.Write(buffer, 0, read);
        }

        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private sealed class RemoteTasksFeed
    {
        [JsonPropertyName("tasks")]
        public List<RemoteTaskItem>? Tasks { get; set; }
    }

    private sealed class RemoteTaskItem
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("platform")]
        public string? Platform { get; set; }

        [JsonPropertyName("refreshDate")]
        public string? RefreshDate { get; set; }

        [JsonPropertyName("pointsLabel")]
        public string? PointsLabel { get; set; }

        [JsonPropertyName("targetUrl")]
        public string? TargetUrl { get; set; }

        [JsonPropertyName("enabled")]
        public bool? Enabled { get; set; }
    }
}
