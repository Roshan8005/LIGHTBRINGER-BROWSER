using Microsoft.Web.WebView2.Core;

namespace Lightbringer.WebView2;

/// <summary>
/// Checks Evergreen WebView2 Runtime availability on Windows.
/// </summary>
public static class WebView2RuntimeChecker
{
    public static bool IsRuntimeAvailable(out string? version)
    {
        try
        {
            version = CoreWebView2Environment.GetAvailableBrowserVersionString();
            return !string.IsNullOrWhiteSpace(version);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            version = null;
            return false;
        }
    }
}
