using Lightbringer.Core.Services;
using Lightbringer.Mobile.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Mobile;

public partial class App : Microsoft.Maui.Controls.Application
{
    public App(IServiceProvider services)
    {
        InitializeComponent();

        var protector = services.GetRequiredService<MauiSecretProtector>();
        protector.InitializeAsync().GetAwaiter().GetResult();

        var dbFactory = services.GetRequiredService<IDbContextFactory<LightbringerDbContext>>();
        using (var db = dbFactory.CreateDbContext())
        {
            db.Database.EnsureCreated();
            db.EnsureAdminSchemaUpgraded();
        }

        var features = services.GetRequiredService<IFeatureRegistry>();
        features.EnsureSeededAsync().GetAwaiter().GetResult();

        var tasks = services.GetRequiredService<IDailyTaskAdminService>();
        tasks.EnsureSeededAsync().GetAwaiter().GetResult();

        var feed = services.GetRequiredService<IDailyTaskFeedService>();
        _ = Task.Run(() => feed.RefreshFeedAsync());

        MainPage = new NavigationPage(services.GetRequiredService<MainPage>())
        {
            BarBackgroundColor = Color.FromArgb("#061124"),
            BarTextColor = Colors.White
        };
    }
}
