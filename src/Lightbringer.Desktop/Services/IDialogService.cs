namespace Lightbringer.Desktop.Services;

public interface IDialogService
{
    bool ConfirmDangerousDownload(string fileName, Uri sourceUri);
    bool ConfirmDeleteProfile(string profileName);
    string? ShowSaveHtmlDialog(string defaultFileName);
    string? ShowOpenHtmlDialog();
}
