using Lightbringer.Application.Services;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class BrowserHomepageConstantsTests
{
    [Fact]
    public void DefaultHomepageUri_UsesVirtualHttpsLocalHost()
    {
        Assert.Equal("https://lightbringer.local/index.html", BrowserHomepageConstants.DefaultHomepageUrl);
        Assert.True(BrowserHomepageConstants.IsInternalHomepageUri(BrowserHomepageConstants.DefaultHomepageUri));
        Assert.True(BrowserHomepageConstants.IsInternalHomepageUri(new Uri("https://LIGHTBRINGER.LOCAL/styles.css")));
        Assert.False(BrowserHomepageConstants.IsInternalHomepageUri(new Uri("https://example.com/")));
        Assert.False(BrowserHomepageConstants.IsInternalHomepageUri(null));
    }
}
