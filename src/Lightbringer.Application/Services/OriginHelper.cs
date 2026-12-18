namespace Lightbringer.Application.Services;

/// <summary>
/// Normalizes URLs to canonical scheme://host[:port] origin strings for permission scoping.
/// </summary>
public static class OriginHelper
{
    public static string NormalizeOrigin(string? rawUrlOrOrigin)
    {
        if (string.IsNullOrWhiteSpace(rawUrlOrOrigin))
        {
            return "unknown";
        }

        if (!Uri.TryCreate(rawUrlOrOrigin.Trim(), UriKind.Absolute, out var uri))
        {
            return rawUrlOrOrigin.Trim().ToLowerInvariant();
        }

        var scheme = uri.Scheme.ToLowerInvariant();
        var host = uri.Host.ToLowerInvariant();
        return uri.IsDefaultPort ? $"{scheme}://{host}" : $"{scheme}://{host}:{uri.Port}";
    }
}
