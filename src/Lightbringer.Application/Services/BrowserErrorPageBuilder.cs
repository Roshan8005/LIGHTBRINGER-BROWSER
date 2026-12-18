using System.Net;

namespace Lightbringer.Application.Services;

/// <summary>
/// Builds clean, XSS-safe HTML error and start pages for the browser shell.
/// </summary>
public static class BrowserErrorPageBuilder
{
    public static string BuildErrorPage(Uri? failedUri, string? errorCode)
    {
        var (title, summary, hint) = DescribeError(errorCode);
        var encodedUrl = WebUtility.HtmlEncode(failedUri?.AbsoluteUri ?? "the requested page");
        var encodedCode = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(errorCode) ? "UnknownError" : errorCode);

        return $$"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="utf-8" />
          <title>{{WebUtility.HtmlEncode(title)}}</title>
          <style>
            body {
              margin: 0;
              font-family: "Segoe UI", system-ui, -apple-system, sans-serif;
              background: #0f172a;
              color: #e2e8f0;
              display: flex;
              align-items: center;
              justify-content: center;
              min-height: 100vh;
            }
            .card {
              max-width: 560px;
              padding: 32px 36px;
              background: #1e293b;
              border: 1px solid #334155;
              border-radius: 12px;
              box-shadow: 0 12px 32px rgba(0, 0, 0, 0.35);
            }
            h1 { margin: 0 0 12px; font-size: 22px; color: #f8fafc; }
            p { margin: 0 0 12px; line-height: 1.55; color: #cbd5e1; }
            .url { font-family: Consolas, monospace; font-size: 13px; color: #93c5fd; word-break: break-all; }
            .code { margin-top: 16px; font-size: 12px; color: #94a3b8; }
          </style>
        </head>
        <body>
          <div class="card">
            <h1>{{WebUtility.HtmlEncode(title)}}</h1>
            <p>{{WebUtility.HtmlEncode(summary)}}</p>
            <p class="url">{{encodedUrl}}</p>
            <p>{{WebUtility.HtmlEncode(hint)}}</p>
            <div class="code">Error code: {{encodedCode}}</div>
          </div>
        </body>
        </html>
        """;
    }

    public static string BuildStartPage()
    {
        return """
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="utf-8" />
          <title>New Tab</title>
          <style>
            body {
              margin: 0;
              font-family: "Segoe UI", system-ui, -apple-system, sans-serif;
              background: linear-gradient(160deg, #0f172a 0%, #1e293b 100%);
              color: #f8fafc;
              display: flex;
              align-items: center;
              justify-content: center;
              min-height: 100vh;
            }
            .hero { text-align: center; padding: 32px; }
            h1 { margin: 0 0 8px; font-size: 32px; letter-spacing: 0.04em; font-weight: 600; }
            p { margin: 0; color: #94a3b8; font-size: 15px; }
            .footer { position: fixed; bottom: 18px; left: 0; right: 0; text-align: center; font-size: 12px; color: #64748b; }
          </style>
        </head>
        <body>
          <div class="hero">
            <h1>LIGHTBRINGER BROWSER</h1>
            <p>Enter a URL or search query in the address bar above to begin.</p>
          </div>
          <div class="footer">Lightbringer Browser &bull; Created by Roshan Kumar Sah</div>
        </body>
        </html>
        """;
    }

    public static string BuildPrivateStartPage()
    {
        return """
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="utf-8" />
          <title>Private Browsing</title>
          <style>
            body {
              margin: 0;
              font-family: "Segoe UI", system-ui, -apple-system, sans-serif;
              background: linear-gradient(160deg, #1e1b4b 0%, #0f172a 100%);
              color: #f8fafc;
              display: flex;
              align-items: center;
              justify-content: center;
              min-height: 100vh;
            }
            .card {
              max-width: 560px;
              padding: 32px 36px;
              background: rgba(30, 27, 75, 0.75);
              border: 1px solid #4338ca;
              border-radius: 12px;
            }
            h1 { margin: 0 0 12px; font-size: 24px; color: #e0e7ff; }
            p { margin: 0 0 10px; line-height: 1.55; color: #cbd5e1; font-size: 14px; }
          </style>
        </head>
        <body>
          <div class="card">
            <h1>Private Browsing</h1>
            <p>Lightbringer will not save your browsing history, open tabs, downloads, cookies, or site permissions after you close this window.</p>
            <p><strong>Note:</strong> Private mode only protects local device privacy. Websites you visit, your employer, and your internet service provider (ISP) can still see your IP address and network activity.</p>
          </div>
        </body>
        </html>
        """;
    }

    private static (string Title, string Summary, string Hint) DescribeError(string? errorCode)
    {
        return errorCode switch
        {
            "HostNameNotResolved" => (
                "Site cannot be reached",
                "The server's DNS address could not be found.",
                "Check the spelling of the address or verify your DNS and network connection."),
            "CertificateCommonNameIsIncorrect" or "CertificateExpired" or "CertificateContainsErrors" or "CertificateRevoked" or "CertificateIsInvalid" => (
                "Your connection is not private",
                "Lightbringer blocked this connection because the site's TLS certificate could not be verified.",
                "Do not proceed unless you trust the network. Lightbringer never bypasses invalid certificates."),
            "Disconnected" or "NetworkChange" => (
                "You appear to be offline",
                "No active internet connection is available.",
                "Reconnect to Wi-Fi or Ethernet and reload the page."),
            "Timeout" => (
                "Connection timed out",
                "The server took too long to respond.",
                "Try reloading the page or checking if the site is experiencing high load."),
            "ServerUnreachable" or "ConnectionRefused" or "ConnectionReset" or "ConnectionFailed" => (
                "Unable to connect",
                "The remote server refused or reset the connection.",
                "Verify the address and port, or check your firewall/proxy settings."),
            _ => (
                "Page could not be loaded",
                "An unexpected network error prevented this page from loading.",
                "Check the address and try reloading.")
        };
    }
}
