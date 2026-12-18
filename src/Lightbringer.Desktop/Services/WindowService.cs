using Lightbringer.Desktop.Services;
using Lightbringer.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Lightbringer.Desktop;

public sealed class WindowService : IWindowService
{
    private readonly IServiceProvider _serviceProvider;

    public WindowService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public void OpenNewWindow(Uri? initialUri = null, string? profileId = null)
    {
        var window = _serviceProvider.GetRequiredService<MainWindow>();
        window.InitialUri = initialUri;
        window.InitialProfileId = profileId;
        window.Show();
    }

    public void OpenPrivateWindow(Uri? initialUri = null)
    {
        var window = _serviceProvider.GetRequiredService<MainWindow>();
        window.InitialUri = initialUri;
        window.IsPrivateWindow = true;
        window.Show();
    }

    public void OpenManageProfilesDialog(Func<Task> onClosedRefresh)
    {
        var vm = _serviceProvider.GetRequiredService<ManageProfilesViewModel>();
        var dlg = new ManageProfilesWindow(vm);
        if (System.Windows.Application.Current?.MainWindow is { } owner)
        {
            dlg.Owner = owner;
        }

        dlg.ShowDialog();
        _ = onClosedRefresh();
    }
}
