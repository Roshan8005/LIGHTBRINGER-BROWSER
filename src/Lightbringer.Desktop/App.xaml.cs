using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Extensions.Logging;
using Lightbringer.Admin;
using Lightbringer.Application.Services;
using Lightbringer.Application.Tabs;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Services;
using Lightbringer.Desktop.Services;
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
        DatabaseBackupService.CreatePreMigrationBackup(paths.DatabasePath);

        var dbFactory = _serviceProvider.GetRequiredService<IDbContextFactory<LightbringerDbContext>>();
        using (var db = dbFactory.CreateDbContext())
        {
            db.Database.EnsureCreated();
        }

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        if (e.Args.Length > 0 &&
            Uri.TryCreate(e.Args[0], UriKind.Absolute, out var startupUri) &&
            (startupUri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
             startupUri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            mainWindow.InitialUri = startupUri;
        }
        mainWindow.Show();

        var sp = _serviceProvider;
        _ = Task.Run(async () =>
        {
            try
            {
                using (var bgDb = await dbFactory.CreateDbContextAsync().ConfigureAwait(false))
                {
                    bgDb.EnsureAdminSchemaUpgraded();
                }

                await sp.GetRequiredService<IFeatureRegistry>().EnsureSeededAsync().ConfigureAwait(false);
                await sp.GetRequiredService<IDailyTaskAdminService>().EnsureSeededAsync().ConfigureAwait(false);
                await sp.GetRequiredService<IDailyTaskFeedService>().RefreshFeedAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                sp.GetService<ILoggerFactory>()
                    ?.CreateLogger("Startup")
                    ?.LogWarning(ex, "Background startup initialization encountered a non-fatal error.");
            }
        });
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

        services.AddDbContextFactory<LightbringerDbContext>((sp, options) =>
        {
            var paths = sp.GetRequiredService<IBrowserPaths>();
            var interceptor = sp.GetRequiredService<SqlitePragmaConnectionInterceptor>();
            options.UseSqlite($"Data Source={paths.DatabasePath}")
                   .AddInterceptors(interceptor);
        });

        services.AddSingleton<ISessionSnapshotService, SessionSnapshotService>();
        services.AddSingleton<IProfileService, ProfileService>();
        services.AddSingleton<IPermissionService, PermissionService>();
        services.AddSingleton<IClearBrowsingDataService, ClearBrowsingDataService>();
        services.AddSingleton<IWorkspaceService, WorkspaceService>();
        services.AddSingleton<IThemePreferenceService, ThemePreferenceService>();
        services.AddSingleton<IAppThemeApplier, AppThemeApplier>();
        services.AddSingleton<ISearchEngineService, SearchEngineService>();
        services.AddSingleton<IBookmarkService, BookmarkService>();
        services.AddSingleton<IHistoryService, HistoryService>();
        services.AddSingleton<IDownloadManager, DownloadService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IWindowService, WindowService>();
        services.AddSingleton<IUpdateCheckService, UpdateCheckService>();
        var defaultsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.defaults.json");
        var defaults = LightbringerDefaults.LoadFromJsonFile(defaultsPath);
        services.AddSingleton(defaults);

        services.AddSingleton<IEntitlementService>(sp =>
            new EntitlementService(sp.GetRequiredService<IDbContextFactory<LightbringerDbContext>>(), EditionTier.Free));
        services.AddSingleton<IAuditLogger, AuditLogger>();
        services.AddSingleton<IFeatureRegistry, FeatureRegistryService>();
        services.AddSingleton<IAdminAuthService, AdminAuthService>();
        services.AddSingleton<IDailyTaskAdminService, DailyTaskAdminService>();
        services.AddSingleton<IDailyTaskFeedService, DailyTaskFeedService>();
        services.AddSingleton<IAdminAnnouncementService, AdminAnnouncementService>();

        services.AddTransient<ITabManager, TabManager>();
        services.AddTransient<IBrowserEngine, WebView2BrowserEngine>();
        services.AddSingleton<Func<IBrowserEngine>>(sp => () => sp.GetRequiredService<IBrowserEngine>());
        services.AddTransient<ManageProfilesViewModel>();
        services.AddTransient<ControlCenterViewModel>();
        services.AddTransient<AdminPanelViewModel>();
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<MainWindow>();
    }
}
