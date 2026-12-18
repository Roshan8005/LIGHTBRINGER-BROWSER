using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;
using Lightbringer.Desktop.ViewModels;

namespace Lightbringer.Desktop;

public partial class ControlCenterWindow : Window
{
    private readonly ControlCenterViewModel _viewModel;

    public ControlCenterWindow(ControlCenterViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.LoadAsync();
    }

    private void OnAttributionNavigate(object sender, RequestNavigateEventArgs e)
    {
        if (e.Uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }

        e.Handled = true;
    }
}
