namespace Lightbringer.Desktop.Services;

public interface IWindowService
{
    void OpenNewWindow(Uri? initialUri = null);
}
