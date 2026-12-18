namespace Lightbringer.Desktop.Services;

public interface IWindowService
{
    void OpenNewWindow(Uri? initialUri = null, string? profileId = null);
    void OpenManageProfilesDialog(Func<Task> onClosedRefresh);
}
