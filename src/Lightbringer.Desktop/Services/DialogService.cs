using System.Windows;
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
