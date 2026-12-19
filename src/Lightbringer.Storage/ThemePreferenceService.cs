using System.Text.Json;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace Lightbringer.Storage;

/// <summary>
/// Persists UI preferences (Theme, Tab Layout, Homepage) in SQLite and resolves Windows System theme.
/// </summary>
public sealed class ThemePreferenceService : IThemePreferenceService
{
    private const string ThemeKey = "theme_mode";
    private const string TabLayoutKey = "tab_layout";
    private const string HomepageKey = "homepage_url";

    private readonly IDbContextFactory<LightbringerDbContext> _dbFactory;

    public ThemePreferenceService(IDbContextFactory<LightbringerDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<ThemeMode> GetThemeModeAsync(string profileId, CancellationToken ct = default)
    {
        var raw = await GetSettingAsync(profileId, ThemeKey, ct).ConfigureAwait(false);
        return Enum.TryParse<ThemeMode>(raw, ignoreCase: true, out var mode) ? mode : ThemeMode.System;
    }

    public Task SetThemeModeAsync(string profileId, ThemeMode mode, CancellationToken ct = default) =>
        SetSettingAsync(profileId, ThemeKey, mode.ToString(), ct);

    public ThemeMode ResolveEffectiveTheme(ThemeMode mode)
    {
        if (mode is ThemeMode.Light or ThemeMode.Dark)
        {
            return mode;
        }

        if (OperatingSystem.IsWindows())
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                var value = key?.GetValue("AppsUseLightTheme");
                if (value is int intVal)
                {
                    return intVal == 1 ? ThemeMode.Light : ThemeMode.Dark;
                }
            }
            catch
            {
                // Graceful fallback to Dark on restricted or non-standard environments.
            }
        }

        return ThemeMode.Dark;
    }

    public async Task<TabLayoutMode> GetTabLayoutAsync(string profileId, CancellationToken ct = default)
    {
        var raw = await GetSettingAsync(profileId, TabLayoutKey, ct).ConfigureAwait(false);
        return Enum.TryParse<TabLayoutMode>(raw, ignoreCase: true, out var layout) ? layout : TabLayoutMode.Horizontal;
    }

    public Task SetTabLayoutAsync(string profileId, TabLayoutMode layout, CancellationToken ct = default) =>
        SetSettingAsync(profileId, TabLayoutKey, layout.ToString(), ct);

    public async Task<string> GetHomepageAsync(string profileId, CancellationToken ct = default)
    {
        var raw = await GetSettingAsync(profileId, HomepageKey, ct).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(raw) ? "https://lightbringer.local/index.html" : raw;
    }

    public Task SetHomepageAsync(string profileId, string homepageUrl, CancellationToken ct = default) =>
        SetSettingAsync(profileId, HomepageKey, string.IsNullOrWhiteSpace(homepageUrl) ? "https://lightbringer.local/index.html" : homepageUrl.Trim(), ct);

    private async Task<string?> GetSettingAsync(string profileId, string key, CancellationToken ct)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var scope = $"profile:{profileId}";
        var row = await db.Settings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ScopeKey == scope && s.SettingKey == key, ct)
            .ConfigureAwait(false);

        if (row is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<string>(row.ValueJson);
        }
        catch
        {
            return row.ValueJson;
        }
    }

    private async Task SetSettingAsync(string profileId, string key, string value, CancellationToken ct)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var scope = $"profile:{profileId}";
        var now = DateTimeOffset.UtcNow.ToString("O");
        var json = JsonSerializer.Serialize(value);

        var row = await db.Settings
            .FirstOrDefaultAsync(s => s.ScopeKey == scope && s.SettingKey == key, ct)
            .ConfigureAwait(false);

        if (row is null)
        {
            db.Settings.Add(new SettingEntity
            {
                ScopeKey = scope,
                SettingKey = key,
                ValueJson = json,
                UpdatedUtc = now
            });
        }
        else
        {
            row.ValueJson = json;
            row.UpdatedUtc = now;
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
