using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Lightbringer.Desktop.ViewModels;
using Lightbringer.WebView2;

namespace Lightbringer.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private Point _dragStartPoint;
    private TabViewModel? _draggedTab;
    private bool _isClosingConfirmed;

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += OnLoaded;
        Closing += OnClosing;
    }

    public Uri? InitialUri { get; set; }
    public string? InitialProfileId { get; set; }
    public bool IsPrivateWindow { get; set; }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync(InitialUri, InitialProfileId, IsPrivateWindow);
        SyncBrowserHost();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.ActiveTab))
        {
            SyncBrowserHost();
        }
    }

    private void SyncBrowserHost()
    {
        if (_viewModel.ActiveTab?.Engine is WebView2BrowserEngine wv2)
        {
            BrowserHost.Content = wv2.VisualControl;
        }
        else
        {
            BrowserHost.Content = null;
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
        {
            AddressBar.Focus();
            AddressBar.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            _viewModel.ToggleFindBarCommand.Execute(null);
            if (_viewModel.IsFindBarOpen)
            {
                FindBox.Focus();
                FindBox.SelectAll();
            }
            e.Handled = true;
        }
    }

    private async void TabItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
        if (sender is Border { Tag: TabViewModel tab })
        {
            _draggedTab = tab;
            if (e.OriginalSource is not Button)
            {
                await _viewModel.SelectTabCommand.ExecuteAsync(tab);
            }
        }
    }

    private void TabItem_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _draggedTab is null)
        {
            return;
        }

        var currentPos = e.GetPosition(null);
        var diff = _dragStartPoint - currentPos;
        if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            if (sender is Border border)
            {
                DragDrop.DoDragDrop(border, _draggedTab, DragDropEffects.Move);
                _draggedTab = null;
            }
        }
    }

    private void TabItem_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(TabViewModel)) || sender is not Border { Tag: TabViewModel targetTab })
        {
            return;
        }

        var sourceTab = (TabViewModel)e.Data.GetData(typeof(TabViewModel))!;
        var oldIndex = _viewModel.Tabs.IndexOf(sourceTab);
        var newIndex = _viewModel.Tabs.IndexOf(targetTab);
        if (oldIndex >= 0 && newIndex >= 0 && oldIndex != newIndex)
        {
            _viewModel.MoveTab(oldIndex, newIndex);
        }
    }

    private void TabItem_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is Border { ContextMenu: { } menu })
        {
            menu.DataContext = _viewModel;
        }
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_isClosingConfirmed)
        {
            return;
        }

        e.Cancel = true;
        _isClosingConfirmed = true;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        var bounds = $"{Left},{Top},{Width},{Height}";
        await _viewModel.SaveAndDisposeOnCloseAsync(bounds);

        Close();
    }
}
