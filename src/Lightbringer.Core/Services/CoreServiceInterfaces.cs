namespace Lightbringer.Core.Services;

/// <summary>
/// Evaluates feature and edition entitlements.
/// </summary>
public interface IEntitlementService
{
    bool IsFeatureEnabled(string featureId);
}

/// <summary>
/// Validates URIs before navigation or external shell execution.
/// </summary>
public interface ISecureUriValidator
{
    bool IsAllowedNavigationUri(Uri uri);
    bool IsSafeExternalLaunchUri(Uri uri);
}

/// <summary>
/// Resolves canonical storage directories for Lightbringer Browser.
/// </summary>
public interface IBrowserPaths
{
    string RootDataDirectory { get; }
    string DatabasePath { get; }
    string ProfilesRootDirectory { get; }
    string PrivateTempRootDirectory { get; }

    string GetProfileUserDataFolder(string profileId);
    string CreatePrivateTempFolder();
}
