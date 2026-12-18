using CommunityToolkit.Mvvm.ComponentModel;

namespace Lightbringer.Desktop.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private string _windowTitle = "Lightbringer Browser";

    [ObservableProperty]
    private string _statusMessage = "Milestone M0 — Ready";
}
