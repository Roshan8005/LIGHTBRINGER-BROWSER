using System.Text.Json;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

public sealed class SearchEngineService : ISearchEngineService
{
    private const string SettingKey = "search_engine";

    private static readonly IReadOnlyList<SearchEnginePreset> Presets =
    [
        new("lightbringer_ai", "Lightbringer AI Chat", "http://127.0.0.1:8787/?q={searchTerms}"),
        new("duckduckgo", "DuckDuckGo", "https://duckduckgo.com/?q={searchTerms}"),
        new("google", "Google", "https://www.google.com/search?q={searchTerms}"),
        new("bing", "Bing", "https://www.bing.com/search?q={searchTerms}"),
        new("brave", "Brave Search", "https://search.brave.com/search?q={searchTerms}")
    ];

    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;

    public SearchEngineService(IDbContextFactory<LightbringerDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public IReadOnlyList<SearchEnginePreset> GetBuiltInPresets() => Presets;

    public async Task<SearchEnginePreset> GetActiveSearchEngineAsync(string profileId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var scopeKey = $"profile:{profileId}";
        var setting = await db.Settings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ScopeKey == scopeKey && s.SettingKey == SettingKey, ct)
            .ConfigureAwait(false);

        if (setting is not null)
        {
            var parsed = JsonSerializer.Deserialize<SearchEnginePreset>(setting.ValueJson);
            if (parsed is not null && !string.IsNullOrWhiteSpace(parsed.UrlTemplate))
            {
                return parsed;
            }
        }

        return Presets[0];
    }

    public async Task SetActiveSearchEngineAsync(string profileId, string presetId, string? customTemplate = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(presetId);

        SearchEnginePreset selected;
        if (string.Equals(presetId, "custom", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(customTemplate) ||
                !customTemplate.Contains("{searchTerms}", StringComparison.Ordinal) ||
                !Uri.TryCreate(customTemplate.Replace("{searchTerms}", "test", StringComparison.Ordinal), UriKind.Absolute, out var testUri) ||
                (!testUri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
                 !testUri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException("Custom search engine URL must be http/https and contain {searchTerms}.", nameof(customTemplate));
            }

            selected = new SearchEnginePreset("custom", "Custom", customTemplate.Trim());
        }
        else
        {
            selected = Presets.FirstOrDefault(p => p.Id.Equals(presetId, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"Unknown search engine preset: {presetId}", nameof(presetId));
        }

        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var scopeKey = $"profile:{profileId}";
        var now = DateTimeOffset.UtcNow.ToString("O");
        var json = JsonSerializer.Serialize(selected);

        var existing = await db.Settings
            .FirstOrDefaultAsync(s => s.ScopeKey == scopeKey && s.SettingKey == SettingKey, ct)
            .ConfigureAwait(false);

        if (existing is null)
        {
            db.Settings.Add(new SettingEntity
            {
                ScopeKey = scopeKey,
                SettingKey = SettingKey,
                ValueJson = json,
                UpdatedUtc = now
            });
        }
        else
        {
            existing.ValueJson = json;
            existing.UpdatedUtc = now;
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
