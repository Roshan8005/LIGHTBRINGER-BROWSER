using Microsoft.Extensions.Configuration;

namespace Lightbringer.Admin;

/// <summary>
/// Typed global configuration defaults loaded from appsettings.defaults.json.
/// </summary>
public sealed class LightbringerDefaults
{
    public string HomepageUrl { get; set; } = "https://lightbringer.local/index.html";
    public string DefaultSearchEngineId { get; set; } = "duckduckgo";
    public string UpdateChannel { get; set; } = "Stable";
    public string DefaultTheme { get; set; } = "System";
    public string TasksFeedUrl { get; set; } = "https://raw.githubusercontent.com/Roshan8005/LIGHTBRINGER-BROWSER/main/docs/tasks-feed.json";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(HomepageUrl) ||
            (!HomepageUrl.Equals("about:blank", StringComparison.OrdinalIgnoreCase) &&
             (!Uri.TryCreate(HomepageUrl, UriKind.Absolute, out var uri) ||
              (!uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
               !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))))
        {
            throw new InvalidOperationException($"Invalid default HomepageUrl: '{HomepageUrl}'.");
        }

        if (string.IsNullOrWhiteSpace(DefaultSearchEngineId))
        {
            throw new InvalidOperationException("DefaultSearchEngineId must not be empty.");
        }

        if (!UpdateChannel.Equals("Stable", StringComparison.OrdinalIgnoreCase) &&
            !UpdateChannel.Equals("Beta", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Unsupported UpdateChannel: '{UpdateChannel}'.");
        }

        if (!DefaultTheme.Equals("System", StringComparison.OrdinalIgnoreCase) &&
            !DefaultTheme.Equals("Light", StringComparison.OrdinalIgnoreCase) &&
            !DefaultTheme.Equals("Dark", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Invalid DefaultTheme: '{DefaultTheme}'.");
        }

        if (string.IsNullOrWhiteSpace(TasksFeedUrl) ||
            !Uri.TryCreate(TasksFeedUrl, UriKind.Absolute, out var feedUri) ||
            !feedUri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Invalid TasksFeedUrl (must be https://): '{TasksFeedUrl}'.");
        }
    }

    public static LightbringerDefaults LoadFromJsonFile(string filePath)
    {
        var defaults = new LightbringerDefaults();
        if (File.Exists(filePath))
        {
            var config = new ConfigurationBuilder()
                .AddJsonFile(filePath, optional: false, reloadOnChange: false)
                .Build();
            var section = config.GetSection("LightbringerDefaults");
            defaults.HomepageUrl = section[nameof(HomepageUrl)] ?? defaults.HomepageUrl;
            defaults.DefaultSearchEngineId = section[nameof(DefaultSearchEngineId)] ?? defaults.DefaultSearchEngineId;
            defaults.UpdateChannel = section[nameof(UpdateChannel)] ?? defaults.UpdateChannel;
            defaults.DefaultTheme = section[nameof(DefaultTheme)] ?? defaults.DefaultTheme;
            defaults.TasksFeedUrl = section["tasks.feed_url"] ?? section[nameof(TasksFeedUrl)] ?? defaults.TasksFeedUrl;
        }

        defaults.Validate();
        return defaults;
    }
}
