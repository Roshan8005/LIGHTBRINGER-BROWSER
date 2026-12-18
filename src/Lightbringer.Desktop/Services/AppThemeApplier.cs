using System.Windows;
using Lightbringer.Core.Services;
using ThemeMode = Lightbringer.Core.Services.ThemeMode;

namespace Lightbringer.Desktop.Services;

public interface IAppThemeApplier
{
    void ApplyTheme(ThemeMode mode);
}

public sealed class AppThemeApplier : IAppThemeApplier
{
    private readonly IThemePreferenceService _themePreferences;

    public AppThemeApplier(IThemePreferenceService themePreferences)
    {
        _themePreferences = themePreferences;
    }

    public void ApplyTheme(ThemeMode mode)
    {
        var effective = _themePreferences.ResolveEffectiveTheme(mode);
        var app = System.Windows.Application.Current;
        if (app is null)
        {
            return;
        }

        var sourceUri = effective == ThemeMode.Light
            ? new Uri("pack://application:,,,/Lightbringer.Desktop;component/Themes/LightTheme.xaml", UriKind.Absolute)
            : new Uri("pack://application:,,,/Lightbringer.Desktop;component/Themes/DarkTheme.xaml", UriKind.Absolute);

        var dict = new ResourceDictionary { Source = sourceUri };
        var merged = app.Resources.MergedDictionaries;
        merged.Clear();
        merged.Add(dict);
    }
}
