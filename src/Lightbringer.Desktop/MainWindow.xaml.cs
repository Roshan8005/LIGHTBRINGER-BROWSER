using System.ComponentModel;
using System.Windows;
using Lightbringer.Core.Engine;
using Lightbringer.Desktop.ViewModels;
using Lightbringer.WebView2;

namespace Lightbringer.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IBrowserEngine _engine;

    public MainWindow(MainWindowViewModel viewModel, IBrowserEngine engine)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _engine = engine;
        DataContext = _viewModel;

        if (_engine is WebView2BrowserEngine wv2)
        {
            BrowserHost.Content = wv2.VisualControl;
        }

        Loaded += OnLoaded;
        Closing += OnClosing;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        await _engine.DisposeAsync();
    }
}
