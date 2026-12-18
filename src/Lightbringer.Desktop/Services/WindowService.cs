using System.Windows;
using Lightbringer.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Lightbringer.Desktop;

public sealed class WindowService : IWindowService
{
    private readonly IServiceProvider _serviceProvider;

    public WindowService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public void OpenNewWindow(Uri? initialUri = null)
    {
        var window = _serviceProvider.GetRequiredService<MainWindow>();
        window.InitialUri = initialUri;
        window.Show();
    }
}
