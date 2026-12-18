using System.Windows;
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
}
