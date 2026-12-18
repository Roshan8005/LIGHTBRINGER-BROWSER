namespace Lightbringer.Application.Services;

/// <summary>
/// Constants and helpers for the built-in offline LIGHTBRINGER GLOBAL homepage.
/// </summary>
public static class BrowserHomepageConstants
{
    public const string LocalHomepageHost = "lightbringer.local";
    public const string DefaultHomepageUrl = "https://lightbringer.local/index.html";
    public static readonly Uri DefaultHomepageUri = new(DefaultHomepageUrl, UriKind.Absolute);

    public static bool IsInternalHomepageUri(Uri? uri) =>
        uri is not null &&
        uri.IsAbsoluteUri &&
        uri.Host.Equals(LocalHomepageHost, StringComparison.OrdinalIgnoreCase);
}
