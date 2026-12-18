namespace Lightbringer.Application.Tabs;

public sealed record TabSuspensionCandidate(
    string TabId,
    bool IsInitialized,
    bool IsSuspended,
    bool IsActive,
    bool IsSplitSecondary,
    bool IsPinned,
    bool IsPlayingAudio,
    DateTimeOffset LastActivatedUtc);

/// <summary>
/// Evaluates idle background tabs for memory suspension.
/// </summary>
public static class IdleTabSuspensionPolicy
{
    public static readonly TimeSpan DefaultIdleThreshold = TimeSpan.FromMinutes(15);

    public static bool IsEligibleForSuspension(
        TabSuspensionCandidate candidate,
        DateTimeOffset nowUtc,
        TimeSpan? idleThreshold = null)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        if (!candidate.IsInitialized ||
            candidate.IsSuspended ||
            candidate.IsActive ||
            candidate.IsSplitSecondary ||
            candidate.IsPinned ||
            candidate.IsPlayingAudio)
        {
            return false;
        }

        var threshold = idleThreshold ?? DefaultIdleThreshold;
        return (nowUtc - candidate.LastActivatedUtc) >= threshold;
    }
}
