using Lightbringer.Desktop.ViewModels;
using Xunit;

namespace Lightbringer.UITests;

public sealed class SmokeTests
{
    [Fact]
    public void MainWindowViewModel_HasExpectedDefaults()
    {
        var vm = new MainWindowViewModel();
        Assert.Equal("Lightbringer Browser", vm.WindowTitle);
        Assert.False(string.IsNullOrWhiteSpace(vm.StatusMessage));
    }
}
