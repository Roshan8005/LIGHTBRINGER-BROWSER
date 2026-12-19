using System.Windows;
using Lightbringer.Desktop.ViewModels;
using Microsoft.Win32;

namespace Lightbringer.Desktop;

public partial class AdminPanelWindow : Window
{
    private readonly AdminPanelViewModel _viewModel;

    public AdminPanelWindow(AdminPanelViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _viewModel.SaveJsonFilePicker = (title, defaultName) =>
        {
            var dlg = new SaveFileDialog
            {
                Title = title,
                FileName = defaultName,
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = ".json"
            };
            return dlg.ShowDialog(this) == true ? dlg.FileName : null;
        };

        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.InitializeAsync();
        Closing += async (_, _) =>
        {
            await _viewModel.OnWindowClosingAsync();
            _viewModel.Dispose();
        };
    }
}
