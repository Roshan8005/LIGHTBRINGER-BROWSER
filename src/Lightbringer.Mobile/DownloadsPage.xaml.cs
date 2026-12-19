using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;

namespace Lightbringer.Mobile;

public partial class DownloadsPage : ContentPage
{
    private readonly IDownloadManager _downloadManager;

    public DownloadsPage(IDownloadManager downloadManager)
    {
        InitializeComponent();
        _downloadManager = downloadManager;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        DownloadsCollection.ItemsSource = await _downloadManager.GetDownloadsAsync("default");
    }

    private async void OnShareClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not DownloadEntity item) return;
        if (!File.Exists(item.TargetPath))
        {
            await DisplayAlertAsync("File Missing", "The downloaded file is not present on local storage.", "OK");
            return;
        }

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = Path.GetFileName(item.TargetPath),
            File = new ShareFile(item.TargetPath)
        });
    }
}
