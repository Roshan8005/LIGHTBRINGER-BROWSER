using System.Windows;
using Lightbringer.Desktop.ViewModels;

namespace Lightbringer.Desktop;

public partial class ManageProfilesWindow : Window
{
    private readonly ManageProfilesViewModel _viewModel;

    public ManageProfilesWindow(ManageProfilesViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.LoadAsync();
    }
}
