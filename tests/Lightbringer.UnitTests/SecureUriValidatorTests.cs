using Lightbringer.Application.Services;
using Lightbringer.Core.Engine;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class SecureUriValidatorTests
{
    private readonly SecureUriValidator _validator = new();

    [Theory]
    [InlineData("https://example.com", true)]
    [InlineData("http://localhost:8080", true)]
    [InlineData("about:blank", true)]
    [InlineData("file:///C:/Windows/System32/cmd.exe", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("vbscript:msgbox(1)", false)]
    [InlineData("ftp://example.com/file", false)]
    public void IsAllowedNavigationUri_EnforcesExpectedSchemes(string rawUri, bool expected)
    {
        var uri = new Uri(rawUri, UriKind.Absolute);
        Assert.Equal(expected, _validator.IsAllowedNavigationUri(uri));
    }

    [Theory]
    [InlineData("https://example.com", true)]
    [InlineData("mailto:test@example.com", true)]
    [InlineData("file:///C:/test.txt", false)]
    [InlineData("javascript:void(0)", false)]
    [InlineData("data:text/html,hi", false)]
    public void IsSafeExternalLaunchUri_BlocksUnsafeSchemes(string rawUri, bool expected)
    {
        var uri = new Uri(rawUri, UriKind.Absolute);
        Assert.Equal(expected, _validator.IsSafeExternalLaunchUri(uri));
    }

    [Fact]
    public void NormalizeAddressInput_ConvertsDomainToHttps()
    {
        var uri = SecureUriValidator.NormalizeAddressInput("example.com");
        Assert.Equal("https://example.com/", uri.AbsoluteUri);
    }

    [Fact]
    public void NormalizeAddressInput_ConvertsSearchTermsToSearchUrl()
    {
        var uri = SecureUriValidator.NormalizeAddressInput("lightbringer browser");
        Assert.Equal("https://duckduckgo.com/?q=lightbringer%20browser", uri.AbsoluteUri);
    }

    [Fact]
    public void BrowserEngineOptions_DefaultsAreHostObjectsAllowedToFalse()
    {
        var options = new BrowserEngineOptions { UserDataFolder = @"C:\temp\lb" };
        Assert.False(options.AreHostObjectsAllowed);
    }
}
