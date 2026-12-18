using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lightbringer.Core.Engine;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;

namespace Lightbringer.Desktop.ViewModels;

public sealed partial class DownloadItemViewModel : ObservableObject
{
    private readonly IDownloadManager _downloadManager;
    private readonly IDownloadHandle? _handle;
    private readonly bool _isPrivate;

    public DownloadItemViewModel(
        DownloadEntity entity,
        IDownloadManager downloadManager,
        IDownloadHandle? handle,
        bool isPrivate)
    {
        Id = entity.Id;
        FileName = Path.GetFileName(entity.TargetPath);
        TargetPath = entity.TargetPath;
        SourceUrl = entity.Url;
        _totalBytes = entity.TotalBytes;
        _receivedBytes = entity.ReceivedBytes;
        _state = Enum.TryParse<DownloadState>(entity.State, out var parsed) ? parsed : DownloadState.InProgress;
        _downloadManager = downloadManager;
        _handle = handle;
        _isPrivate = isPrivate;

        if (_handle is not null)
        {
            _handle.Changed += OnHandleChanged;
        }
    }

    public string Id { get; }
    public string FileName { get; }
    public string TargetPath { get; }
    public string SourceUrl { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressPercent))]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    private long _receivedBytes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressPercent))]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    private long? _totalBytes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInProgress))]
    [NotifyPropertyChangedFor(nameof(IsCompleted))]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    private DownloadState _state;

    public bool IsInProgress => State == DownloadState.InProgress;
    public bool IsCompleted => State == DownloadState.Completed;
    public bool CanPause => _handle?.CanPause ?? false;

    public double ProgressPercent =>
        TotalBytes is > 0 ? Math.Clamp((double)ReceivedBytes / TotalBytes.Value * 100.0, 0, 100) : 0;

    public string ProgressText
    {
        get
        {
            if (State != DownloadState.InProgress)
            {
                return State.ToString();
            }

            return TotalBytes is > 0
                ? $"{FormatBytes(ReceivedBytes)} / {FormatBytes(TotalBytes.Value)} ({ProgressPercent:0}%)"
                : $"{FormatBytes(ReceivedBytes)}";
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        _handle?.Cancel();
        State = DownloadState.Cancelled;
    }

    [RelayCommand]
    private void Pause()
    {
        _handle?.Pause();
    }

    [RelayCommand]
    private void Resume()
    {
        _handle?.Resume();
    }

    [RelayCommand]
    private void OpenFile()
    {
        if (IsCompleted && File.Exists(TargetPath))
        {
            Process.Start(new ProcessStartInfo(TargetPath) { UseShellExecute = true });
        }
    }

    [RelayCommand]
    private void RevealInExplorer()
    {
        if (File.Exists(TargetPath))
        {
            Process.Start("explorer.exe", $"/select,\"{TargetPath}\"");
        }
    }

    private async void OnHandleChanged(object? sender, EventArgs e)
    {
        if (_handle is null)
        {
            return;
        }

        ReceivedBytes = _handle.ReceivedBytes;
        TotalBytes = _handle.TotalBytes;
        State = _handle.State;
        await _downloadManager.UpdateProgressAsync(Id, ReceivedBytes, TotalBytes, State, _isPrivate);
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.0} KB";
        return $"{bytes / (1024.0 * 1024.0):0.0} MB";
    }
}
