namespace Lightbringer.Core.Services;

public enum EditionTier
{
    Free = 0,
    Plus = 1,
    Pro = 2,
    Enterprise = 3
}

/// <summary>
/// Evaluates feature and edition entitlements.
/// </summary>
public interface IEntitlementService
{
    EditionTier CurrentEdition { get; }
    bool IsFeatureEnabled(string featureId);
    bool IsEditionEligible(EditionTier requiredTier);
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
    string HomepageDataDirectory { get; }

    string GetProfileUserDataFolder(string profileId);
    string CreatePrivateTempFolder();
}
