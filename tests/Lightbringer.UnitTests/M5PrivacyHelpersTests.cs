using Lightbringer.Application.Services;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class M5PrivacyHelpersTests
{
    [Theory]
    [InlineData("https://EXAMPLE.COM/path?q=1", "https://example.com")]
    [InlineData("https://example.com:443/login", "https://example.com")]
    [InlineData("http://localhost:8080/api", "http://localhost:8080")]
    [InlineData("https://sub.domain.org:8443/", "https://sub.domain.org:8443")]
    public void OriginHelper_NormalizesSchemeHostAndNonDefaultPort(string input, string expected)
    {
        Assert.Equal(expected, OriginHelper.NormalizeOrigin(input));
    }
}
