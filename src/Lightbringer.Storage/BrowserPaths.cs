using Lightbringer.Core.Services;

namespace Lightbringer.Storage;

/// <summary>
/// Resolves canonical local storage paths under %LOCALAPPDATA%\Lightbringer.
/// </summary>
public sealed class BrowserPaths : IBrowserPaths
{
    public BrowserPaths(string? customRoot = null)
    {
        var baseDir = customRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Lightbringer");

        RootDataDirectory = Path.Combine(baseDir, "data");
        DatabasePath = Path.Combine(RootDataDirectory, "lightbringer.db");
        ProfilesRootDirectory = Path.Combine(baseDir, "profiles");
        PrivateTempRootDirectory = Path.Combine(baseDir, "TempPrivate");
        HomepageDataDirectory = Path.Combine(baseDir, "homepage-data");
    }

    public string RootDataDirectory { get; }
    public string DatabasePath { get; }
    public string ProfilesRootDirectory { get; }
    public string PrivateTempRootDirectory { get; }
    public string HomepageDataDirectory { get; }

    public string GetProfileUserDataFolder(string profileId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        return Path.Combine(ProfilesRootDirectory, profileId, "webview2");
    }

    public string CreatePrivateTempFolder()
    {
        var path = Path.Combine(PrivateTempRootDirectory, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
