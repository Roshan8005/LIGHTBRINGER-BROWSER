using Lightbringer.Application.Services;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class M3BrowsingHelpersTests
{
    [Theory]
    [InlineData("setup.exe", true)]
    [InlineData("installer.MSI", true)]
    [InlineData("script.ps1", true)]
    [InlineData("run.bat", true)]
    [InlineData("saver.scr", true)]
    [InlineData("macro.vbs", true)]
    [InlineData("build.cmd", true)]
    [InlineData("document.pdf", false)]
    [InlineData("archive.zip", false)]
    [InlineData("", false)]
    public void DangerousFileClassifier_IdentifiesExecutableAndScriptExtensions(string fileName, bool expected)
    {
        Assert.Equal(expected, DangerousFileClassifier.IsDangerousExtension(fileName));
    }

    [Theory]
    [InlineData("https://www.google.com/search?q={searchTerms}", "dotnet 10", "https://www.google.com/search?q=dotnet%2010")]
    [InlineData("https://www.bing.com/search?q={searchTerms}", "wpf mvvm", "https://www.bing.com/search?q=wpf%20mvvm")]
    [InlineData("https://search.brave.com/search?q={searchTerms}", "c# 14", "https://search.brave.com/search?q=c%23%2014")]
    public void NormalizeAddressInput_FormatsSearchTermsTemplate(string template, string query, string expected)
    {
        var uri = SecureUriValidator.NormalizeAddressInput(query, template);
        Assert.Equal(expected, uri.AbsoluteUri);
    }
}
