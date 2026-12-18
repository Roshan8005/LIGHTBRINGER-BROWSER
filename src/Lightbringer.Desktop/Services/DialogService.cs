using System.Windows;
using System.Windows.Controls;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Services;
using Microsoft.Win32;

namespace Lightbringer.Desktop.Services;

public sealed class DialogService : IDialogService
{
    public bool ConfirmDangerousDownload(string fileName, Uri sourceUri)
    {
        var result = MessageBox.Show(
            $"The file \"{fileName}\" from {sourceUri.Host} is an executable or script type that may harm your device.\n\n" +
            "Do you want to keep and download this file?",
            "Potentially Dangerous Download",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        return result == MessageBoxResult.Yes;
    }

    public bool ConfirmDeleteProfile(string profileName)
    {
        var result = MessageBox.Show(
            $"Delete profile \"{profileName}\" and permanently remove its local browsing data, cookies, and history from disk?",
            "Delete Profile",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        return result == MessageBoxResult.Yes;
    }

    public PermissionPromptResult PromptPermission(string origin, PermissionKind kind)
    {
        var rememberBox = new CheckBox
        {
            Content = "Remember my decision for this site",
            IsChecked = true,
            Foreground = System.Windows.Media.Brushes.LightGray,
            Margin = new Thickness(0, 12, 0, 14)
        };

        var decision = PermissionDecision.Deny;
        var dlg = new Window
        {
            Title = "Site Permission Request",
            Width = 420,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(15, 23, 42)),
            Foreground = System.Windows.Media.Brushes.White
        };

        if (System.Windows.Application.Current?.MainWindow is { IsVisible: true } owner)
        {
            dlg.Owner = owner;
        }

        var allowBtn = new Button { Content = "Allow", Width = 84, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 8, 0) };
        allowBtn.Click += (_, _) => { decision = PermissionDecision.Allow; dlg.DialogResult = true; };

        var denyBtn = new Button { Content = "Deny", Width = 84, Padding = new Thickness(8, 4, 8, 4), IsDefault = true };
        denyBtn.Click += (_, _) => { decision = PermissionDecision.Deny; dlg.DialogResult = false; };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(allowBtn);
        buttons.Children.Add(denyBtn);

        var root = new StackPanel { Margin = new Thickness(18) };
        root.Children.Add(new TextBlock
        {
            Text = $"{origin} wants to access: {kind}",
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(rememberBox);
        root.Children.Add(buttons);
        dlg.Content = root;

        dlg.ShowDialog();
        return new PermissionPromptResult(decision, rememberBox.IsChecked == true);
    }

    public ClearBrowsingDataOptions? PromptClearBrowsingData()
    {
        var historyBox = new CheckBox { Content = "Browsing history", IsChecked = true, Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(0, 0, 0, 8) };
        var downloadsBox = new CheckBox { Content = "Download history", IsChecked = true, Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(0, 0, 0, 8) };
        var cookiesBox = new CheckBox { Content = "Cookies, cache, and site storage", IsChecked = true, Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(0, 0, 0, 8) };
        var permsBox = new CheckBox { Content = "Saved site permissions", IsChecked = false, Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(0, 0, 0, 14) };

        ClearBrowsingDataOptions? result = null;
        var dlg = new Window
        {
            Title = "Clear Browsing Data",
            Width = 380,
            Height = 250,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(15, 23, 42)),
            Foreground = System.Windows.Media.Brushes.White
        };

        if (System.Windows.Application.Current?.MainWindow is { IsVisible: true } owner)
        {
            dlg.Owner = owner;
        }

        var clearBtn = new Button { Content = "Clear Data", Width = 96, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 8, 0) };
        clearBtn.Click += (_, _) =>
        {
            result = new ClearBrowsingDataOptions(
                historyBox.IsChecked == true,
                downloadsBox.IsChecked == true,
                permsBox.IsChecked == true,
                cookiesBox.IsChecked == true);
            dlg.DialogResult = true;
        };

        var cancelBtn = new Button { Content = "Cancel", Width = 80, Padding = new Thickness(8, 4, 8, 4), IsCancel = true };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(clearBtn);
        buttons.Children.Add(cancelBtn);

        var root = new StackPanel { Margin = new Thickness(18) };
        root.Children.Add(new TextBlock { Text = "Select data to clear for the active profile:", FontSize = 13.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) });
        root.Children.Add(historyBox);
        root.Children.Add(downloadsBox);
        root.Children.Add(cookiesBox);
        root.Children.Add(permsBox);
        root.Children.Add(buttons);
        dlg.Content = root;

        dlg.ShowDialog();
        return result;
    }

    public string? ShowSaveHtmlDialog(string defaultFileName)
    {
        var dlg = new SaveFileDialog
        {
            FileName = defaultFileName,
            DefaultExt = ".html",
            Filter = "HTML Files (*.html)|*.html|All Files (*.*)|*.*"
        };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public string? ShowOpenHtmlDialog()
    {
        var dlg = new OpenFileDialog
        {
            DefaultExt = ".html",
            Filter = "HTML Files (*.html;*.htm)|*.html;*.htm|All Files (*.*)|*.*"
        };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }
}
