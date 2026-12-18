namespace Lightbringer.Desktop.Services;

public interface IDialogService
{
    bool ConfirmDangerousDownload(string fileName, Uri sourceUri);
    string? ShowSaveHtmlDialog(string defaultFileName);
    string? ShowOpenHtmlDialog();
}
