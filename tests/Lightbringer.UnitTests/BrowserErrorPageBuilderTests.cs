using Lightbringer.Application.Services;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class BrowserErrorPageBuilderTests
{
    [Theory]
    [InlineData("HostNameNotResolved", "Site cannot be reached")]
    [InlineData("CertificateExpired", "Your connection is not private")]
    [InlineData("Disconnected", "You appear to be offline")]
    [InlineData("Timeout", "Connection timed out")]
    [InlineData("ServerUnreachable", "Unable to connect")]
    public void BuildErrorPage_MapsKnownErrorCodes(string errorCode, string expectedTitle)
    {
        var html = BrowserErrorPageBuilder.BuildErrorPage(new Uri("https://example.invalid/"), errorCode);
        Assert.Contains(expectedTitle, html, StringComparison.Ordinal);
        Assert.Contains("https://example.invalid/", html, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildErrorPage_HtmlEncodesUntrustedUrlAndCode()
    {
        var uri = new Uri("https://example.com/?q=%3Cscript%3Ealert(1)%3C/script%3E");
        var html = BrowserErrorPageBuilder.BuildErrorPage(uri, "<img src=x onerror=alert(1)>");
        Assert.DoesNotContain("<img src=x", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;img src=x", html, StringComparison.Ordinal);
    }
}
