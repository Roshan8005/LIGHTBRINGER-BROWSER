using Lightbringer.Core.Services;

namespace Lightbringer.Application.Services;

/// <summary>
/// Validates navigation and external launch URIs per SECURITY.md.
/// </summary>
public sealed class SecureUriValidator : ISecureUriValidator
{
    private static readonly HashSet<string> AllowedNavigationSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        Uri.UriSchemeHttp,
        Uri.UriSchemeHttps,
        "about"
    };

    private static readonly HashSet<string> AllowedExternalSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        Uri.UriSchemeHttp,
        Uri.UriSchemeHttps,
        Uri.UriSchemeMailto
    };

    public bool IsAllowedNavigationUri(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri)
        {
            return false;
        }

        return AllowedNavigationSchemes.Contains(uri.Scheme);
    }

    public bool IsSafeExternalLaunchUri(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri)
        {
            return false;
        }

        // Explicitly block file://, javascript:, data:, vbscript:, etc.
        return AllowedExternalSchemes.Contains(uri.Scheme);
    }

    public static Uri NormalizeAddressInput(string rawInput, string searchUrlTemplate = "https://duckduckgo.com/?q={searchTerms}")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawInput);
        var trimmed = rawInput.Trim();

        if (trimmed.StartsWith("about:", StringComparison.OrdinalIgnoreCase) &&
            Uri.TryCreate(trimmed, UriKind.Absolute, out var aboutUri))
        {
            return aboutUri;
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absoluteUri) &&
            (absoluteUri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
             absoluteUri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            return absoluteUri;
        }

        if (!trimmed.Contains(' ', StringComparison.Ordinal) &&
            trimmed.Contains('.', StringComparison.Ordinal) &&
            Uri.TryCreate($"https://{trimmed}", UriKind.Absolute, out var httpsUri))
        {
            return httpsUri;
        }

        var encodedQuery = Uri.EscapeDataString(trimmed);
        var formatted = searchUrlTemplate.Contains("{searchTerms}", StringComparison.Ordinal)
            ? searchUrlTemplate.Replace("{searchTerms}", encodedQuery, StringComparison.Ordinal)
            : string.Format(searchUrlTemplate, encodedQuery);
        return new Uri(formatted, UriKind.Absolute);
    }
}
