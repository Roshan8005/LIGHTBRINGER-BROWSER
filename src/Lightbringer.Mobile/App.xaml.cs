using Lightbringer.Core.Services;
using Lightbringer.Mobile.Services;
using Lightbringer.Storage;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Mobile;

public partial class App : Microsoft.Maui.Controls.Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;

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
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var rootPage = new NavigationPage(_services.GetRequiredService<MainPage>())
        {
            BarBackgroundColor = Color.FromArgb("#061124"),
            BarTextColor = Colors.White
        };

        return new Window(rootPage);
    }

    protected override void OnResume()
    {
        base.OnResume();
        if (Windows.FirstOrDefault()?.Page is NavigationPage navigationPage &&
            navigationPage.CurrentPage is AdminPage adminPage)
        {
            adminPage.OnAppResume();
        }
    }
}
