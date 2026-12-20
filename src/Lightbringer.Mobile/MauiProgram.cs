using Lightbringer.Admin;
using Lightbringer.Application.Services;
using Lightbringer.Core.Services;
using Lightbringer.Mobile.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;

namespace Lightbringer.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.ConfigureMauiHandlers(handlers =>
        {
#if IOS
            handlers.AddHandler<PrivateSessionWebView, PrivateSessionWebViewHandler>();
#elif ANDROID
            handlers.AddHandler<PrivateSessionWebView, WebViewHandler>();
#endif
        });
#if DEBUG
        builder.Logging.AddDebug();
#endif

        ConfigurePlatformWebViewSecurity();

        var appRoot = Path.Combine(FileSystem.AppDataDirectory, "Lightbringer");
        var paths = new BrowserPaths(appRoot);
        Directory.CreateDirectory(paths.RootDataDirectory);
        Directory.CreateDirectory(paths.ProfilesRootDirectory);
        Directory.CreateDirectory(paths.HomepageDataDirectory);

        builder.Services.AddSingleton<IBrowserPaths>(paths);
        builder.Services.AddSingleton<ISecureUriValidator, SecureUriValidator>();
        builder.Services.AddSingleton<SqlitePragmaConnectionInterceptor>();

        builder.Services.AddDbContextFactory<LightbringerDbContext>((sp, options) =>
        {
            var p = sp.GetRequiredService<IBrowserPaths>();
            var interceptor = sp.GetRequiredService<SqlitePragmaConnectionInterceptor>();
            options.UseSqlite($"Data Source={p.DatabasePath}")
                   .AddInterceptors(interceptor);
        });

        var secretProtector = new MauiSecretProtector();
        builder.Services.AddSingleton(secretProtector);
        builder.Services.AddSingleton<ISecretProtector>(secretProtector);

        builder.Services.AddSingleton(new LightbringerDefaults());
        builder.Services.AddSingleton<IProfileService, ProfileService>();
        builder.Services.AddSingleton<IBookmarkService, BookmarkService>();
        builder.Services.AddSingleton<IHistoryService, HistoryService>();
        builder.Services.AddSingleton<IDownloadManager, DownloadService>();
        builder.Services.AddSingleton<IAuditLogger, AuditLogger>();
        builder.Services.AddSingleton<IFeatureRegistry, FeatureRegistryService>();
        builder.Services.AddSingleton<IAdminAuthService, AdminAuthService>();
        builder.Services.AddSingleton<IDailyTaskAdminService, DailyTaskAdminService>();
        builder.Services.AddSingleton<IDailyTaskFeedService, DailyTaskFeedService>();
        builder.Services.AddSingleton<IAdminAnnouncementService, AdminAnnouncementService>();

        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<AdminPage>();
        builder.Services.AddTransient<BookmarksPage>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<DownloadsPage>();

        return builder.Build();
    }

    private static void ConfigurePlatformWebViewSecurity()
    {
        WebViewHandler.Mapper.AppendToMapping("LightbringerSecurity", (handler, _) =>
        {
#if ANDROID
            var settings = handler.PlatformView.Settings;
            settings.JavaScriptEnabled = true;
            settings.DomStorageEnabled = true;
            settings.AllowFileAccessFromFileURLs = false;
            settings.AllowUniversalAccessFromFileURLs = false;
            settings.MixedContentMode = Android.Webkit.MixedContentHandling.NeverAllow;
            // No AddJavascriptInterface bridge is installed on internet origins.
#endif
        });
    }
}
