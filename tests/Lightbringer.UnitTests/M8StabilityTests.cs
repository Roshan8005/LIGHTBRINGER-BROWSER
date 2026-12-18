using Lightbringer.Application.Tabs;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class M8StabilityTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void IdleTabSuspensionPolicy_SkipsActivePinnedSplitAudioAndRecentTabs()
    {
        var oldTime = Now.AddMinutes(-20);

        Assert.False(IdleTabSuspensionPolicy.IsEligibleForSuspension(
            new TabSuspensionCandidate("t1", true, false, IsActive: true, false, false, false, oldTime), Now));

        Assert.False(IdleTabSuspensionPolicy.IsEligibleForSuspension(
            new TabSuspensionCandidate("t2", true, false, false, IsSplitSecondary: true, false, false, oldTime), Now));

        Assert.False(IdleTabSuspensionPolicy.IsEligibleForSuspension(
            new TabSuspensionCandidate("t3", true, false, false, false, IsPinned: true, false, oldTime), Now));

        Assert.False(IdleTabSuspensionPolicy.IsEligibleForSuspension(
            new TabSuspensionCandidate("t4", true, false, false, false, false, IsPlayingAudio: true, oldTime), Now));

        Assert.False(IdleTabSuspensionPolicy.IsEligibleForSuspension(
            new TabSuspensionCandidate("t5", IsInitialized: false, false, false, false, false, false, oldTime), Now));

        Assert.False(IdleTabSuspensionPolicy.IsEligibleForSuspension(
            new TabSuspensionCandidate("t6", true, IsSuspended: true, false, false, false, false, oldTime), Now));

        Assert.False(IdleTabSuspensionPolicy.IsEligibleForSuspension(
            new TabSuspensionCandidate("t7", true, false, false, false, false, false, Now.AddMinutes(-5)), Now));

        // Eligible idle background tab
        Assert.True(IdleTabSuspensionPolicy.IsEligibleForSuspension(
            new TabSuspensionCandidate("t8", true, false, false, false, false, false, oldTime), Now));
    }
}
