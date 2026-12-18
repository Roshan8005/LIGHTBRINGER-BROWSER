using System.IO;
using System.Windows;
using Lightbringer.Admin;
using Lightbringer.Application.Services;
using Lightbringer.Core.Services;
using Lightbringer.Desktop.ViewModels;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lightbringer.Desktop;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var paths = _serviceProvider.GetRequiredService<IBrowserPaths>();
        Directory.CreateDirectory(paths.RootDataDirectory);
        Directory.CreateDirectory(paths.ProfilesRootDirectory);

        using (var scope = _serviceProvider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LightbringerDbContext>();
            db.Database.EnsureCreated();
        }

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IBrowserPaths>(_ => new BrowserPaths());
        services.AddSingleton<ISecureUriValidator, SecureUriValidator>();
        services.AddSingleton<SqlitePragmaConnectionInterceptor>();

        services.AddDbContext<LightbringerDbContext>((sp, options) =>
        {
            var paths = sp.GetRequiredService<IBrowserPaths>();
            var interceptor = sp.GetRequiredService<SqlitePragmaConnectionInterceptor>();
            options.UseSqlite($"Data Source={paths.DatabasePath}")
                   .AddInterceptors(interceptor);
        });

        services.AddScoped<IEntitlementService, EntitlementService>();
        services.AddScoped<AuditLogger>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
    }
}
