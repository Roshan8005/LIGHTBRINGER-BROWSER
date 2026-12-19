using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;

namespace Lightbringer.Mobile;

public partial class BookmarksPage : ContentPage
{
    private readonly IBookmarkService _bookmarkService;
    private string? _currentUrl;
    private string? _currentTitle;
    private Action<string>? _onNavigate;

    public BookmarksPage(IBookmarkService bookmarkService)
    {
        InitializeComponent();
        _bookmarkService = bookmarkService;
    }

    public void Configure(string? currentUrl, string? currentTitle, Action<string> onNavigate)
    {
        _currentUrl = currentUrl;
        _currentTitle = currentTitle;
        _onNavigate = onNavigate;
        AddCurrentButton.IsEnabled = !string.IsNullOrWhiteSpace(currentUrl) &&
                                      currentUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        BookmarksCollection.ItemsSource = await _bookmarkService.GetBookmarksAsync("default");
    }

    private async void OnAddCurrentClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_currentUrl)) return;
        var title = string.IsNullOrWhiteSpace(_currentTitle) ? _currentUrl : _currentTitle;
        await _bookmarkService.AddBookmarkAsync("default", title, _currentUrl);
        await RefreshAsync();
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not BookmarkEntity item) return;
        await _bookmarkService.DeleteBookmarkAsync(item.Id);
        await RefreshAsync();
    }

    private async void OnBookmarkSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not BookmarkEntity item) return;
        BookmarksCollection.SelectedItem = null;
        _onNavigate?.Invoke(item.Url);
        await Navigation.PopAsync();
    }
}
