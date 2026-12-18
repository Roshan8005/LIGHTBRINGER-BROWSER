using System.Windows;
using Lightbringer.Desktop.ViewModels;

namespace Lightbringer.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
