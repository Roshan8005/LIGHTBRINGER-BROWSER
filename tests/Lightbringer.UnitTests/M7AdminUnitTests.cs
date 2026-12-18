using Lightbringer.Admin;
using Lightbringer.Core.Services;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class M7AdminUnitTests
{
    [Fact]
    public void LightbringerDefaults_ValidatesValidAndRejectsInvalidValues()
    {
        var valid = new LightbringerDefaults();
        valid.Validate();

        var badHome = new LightbringerDefaults { HomepageUrl = "javascript:alert(1)" };
        Assert.Throws<InvalidOperationException>(() => badHome.Validate());

        var badChannel = new LightbringerDefaults { UpdateChannel = "Canary" };
        Assert.Throws<InvalidOperationException>(() => badChannel.Validate());

        var badTheme = new LightbringerDefaults { DefaultTheme = "Neon" };
        Assert.Throws<InvalidOperationException>(() => badTheme.Validate());
    }

    [Fact]
    public void AuditLogger_IsStrictlyAppendOnly_HasNoDeleteOrUpdateMethods()
    {
        var methods = typeof(IAuditLogger).GetMethods().Select(m => m.Name).ToList();
        Assert.DoesNotContain(methods, m => m.Contains("Delete", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(methods, m => m.Contains("Remove", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(methods, m => m.Contains("Update", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(methods, m => m.Contains("Clear", StringComparison.OrdinalIgnoreCase));
    }
}
