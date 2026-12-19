using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;

namespace Lightbringer.Mobile;

public partial class HistoryPage : ContentPage
{
    private readonly IHistoryService _historyService;
    private Action<string>? _onNavigate;

    public HistoryPage(IHistoryService historyService)
    {
        InitializeComponent();
        _historyService = historyService;
    }

    public void Configure(Action<string> onNavigate) => _onNavigate = onNavigate;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        HistoryCollection.ItemsSource = await _historyService.SearchHistoryAsync("default", limit: 150);
    }

    private async void OnClearAllClicked(object? sender, EventArgs e)
    {
        await _historyService.ClearAllAsync("default");
        HistoryCollection.ItemsSource = Array.Empty<HistoryEntryEntity>();
    }

    private async void OnHistorySelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not HistoryEntryEntity item) return;
        HistoryCollection.SelectedItem = null;
        _onNavigate?.Invoke(item.Url);
        await Navigation.PopAsync();
    }
}
