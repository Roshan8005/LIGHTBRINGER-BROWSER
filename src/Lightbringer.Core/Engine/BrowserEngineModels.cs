namespace Lightbringer.Core.Engine;

/// <summary>
/// Initialization options for an <see cref="IBrowserEngine"/> instance.
/// </summary>
public sealed record BrowserEngineOptions
{
    public required string UserDataFolder { get; init; }
    public bool IsPrivate { get; init; }
    public string? ProxyUrl { get; init; }
    public string? UserAgent { get; init; }
    public string? VirtualHostName { get; init; }
    public string? VirtualHostFolderPath { get; init; }
    public string? HomepageDataHostName { get; init; }
    public string? HomepageDataFolderPath { get; init; }

    /// <summary>
    /// Must remain false for all internet origins per SECURITY.md.
    /// </summary>
    public bool AreHostObjectsAllowed { get; init; } = false;
}

public enum PermissionKind
{
    Unknown = 0,
    Microphone = 1,
    Camera = 2,
    Geolocation = 3,
    Notifications = 4,
    ClipboardRead = 5,
    Autoplay = 6,
    FileReadWrite = 7
}

public enum PermissionDecision
{
    Default = 0,
    Allow = 1,
    Deny = 2
}

public enum DownloadState
{
    InProgress = 0,
    Completed = 1,
    Cancelled = 2,
    Interrupted = 3
}

public sealed class NavigationEventArgs : EventArgs
{
    public NavigationEventArgs(Uri uri, bool isUserInitiated, bool isRedirect)
    {
        Uri = uri;
        IsUserInitiated = isUserInitiated;
        IsRedirect = isRedirect;
    }

    public Uri Uri { get; }
    public bool IsUserInitiated { get; }
    public bool IsRedirect { get; }
    public bool Cancel { get; set; }
}

public sealed class NavigationCompletedEventArgs : EventArgs
{
    public NavigationCompletedEventArgs(Uri? uri, bool isSuccess, int? httpStatusCode = null, string? errorMessage = null)
    {
        Uri = uri;
        IsSuccess = isSuccess;
        HttpStatusCode = httpStatusCode;
        ErrorMessage = errorMessage;
    }

    public Uri? Uri { get; }
    public bool IsSuccess { get; }
    public int? HttpStatusCode { get; }
    public string? ErrorMessage { get; }
}

public sealed class NewWindowRequestEventArgs : EventArgs
{
    public NewWindowRequestEventArgs(Uri uri, bool isUserInitiated)
    {
        Uri = uri;
        IsUserInitiated = isUserInitiated;
    }

    public Uri Uri { get; }
    public bool IsUserInitiated { get; }
    public bool Handled { get; set; }
}

public sealed class PermissionRequestEventArgs : EventArgs
{
    public PermissionRequestEventArgs(string origin, PermissionKind permissionKind, bool isUserInitiated)
    {
        Origin = origin;
        PermissionKind = permissionKind;
        IsUserInitiated = isUserInitiated;
    }

    public string Origin { get; }
    public PermissionKind PermissionKind { get; }
    public bool IsUserInitiated { get; }
    public PermissionDecision Decision { get; set; } = PermissionDecision.Default;
}

public interface IDownloadHandle
{
    Uri Uri { get; }
    string TargetPath { get; }
    long? TotalBytes { get; }
    long ReceivedBytes { get; }
    DownloadState State { get; }
    bool CanPause { get; }
    event EventHandler? Changed;
    void Cancel();
    void Pause();
    void Resume();
}

public sealed class DownloadRequestEventArgs : EventArgs
{
    public DownloadRequestEventArgs(Uri uri, string suggestedFileName, long? totalBytes = null, IDownloadHandle? handle = null)
    {
        Uri = uri;
        SuggestedFileName = suggestedFileName;
        TotalBytes = totalBytes;
        Handle = handle;
    }

    public Uri Uri { get; }
    public string SuggestedFileName { get; }
    public long? TotalBytes { get; }
    public IDownloadHandle? Handle { get; }
    public bool Cancel { get; set; }
    public bool Handled { get; set; }
    public string? TargetPath { get; set; }
}
