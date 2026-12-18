using System.Diagnostics;
using System.IO;
using System.Windows;
using Lightbringer.Admin;
using Lightbringer.Application.Services;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Services;
using Lightbringer.Desktop.ViewModels;
using Lightbringer.Storage;
using Lightbringer.WebView2;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lightbringer.Desktop;

public partial class App : System.Windows.Application
{
    private const string WebView2DownloadUrl = "https://developer.microsoft.com/en-us/microsoft-edge/webview2/#download-section";
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var uriValidator = _serviceProvider.GetRequiredService<ISecureUriValidator>();
        if (!WebView2RuntimeChecker.IsRuntimeAvailable(out _))
        {
            var result = MessageBox.Show(
                "Lightbringer Browser requires the Microsoft Edge WebView2 Evergreen Runtime, which was not found on this machine.\n\n" +
                $"Would you like to open the Microsoft WebView2 download page?\n({WebView2DownloadUrl})",
                "WebView2 Runtime Required",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes &&
                Uri.TryCreate(WebView2DownloadUrl, UriKind.Absolute, out var downloadUri) &&
                uriValidator.IsSafeExternalLaunchUri(downloadUri))
            {
                Process.Start(new ProcessStartInfo(downloadUri.AbsoluteUri) { UseShellExecute = true });
            }

            Shutdown(1);
            return;
        }

        var paths = _serviceProvider.GetRequiredService<IBrowserPaths>();
        Directory.CreateDirectory(paths.RootDataDirectory);
        Directory.CreateDirectory(paths.ProfilesRootDirectory);
        PrivateTempSweeper.SweepOrphanedFolders(paths.PrivateTempRootDirectory);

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
        services.AddSingleton<IBrowserEngine, WebView2BrowserEngine>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
    }
}
