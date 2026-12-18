namespace Sholto.App.Tests;

/// <summary>The magnet's snap thresholds and bar window keep the values they had as consts in
/// <c>MagnetSnap</c>.</summary>
public class MagnetismOptionsDefaultsTests
{
    [Fact]
    public void Snap_thresholds_and_bar_window_are_pinned()
    {
        var options = new MagnetismOptions();

        Assert.Equal(0.3, options.EngageThreshold);
        Assert.Equal(0.15, options.DisengageThreshold);
        Assert.Equal(0.5, options.PhaseWindowBeats);
        Assert.Equal(20, options.LockToleranceMs);
        Assert.Equal(TimeSpan.FromMilliseconds(250), options.LockSettle);
    }

    [Fact]
    public void Centre_zone_defaults_are_pinned()
    {
        var options = new MagnetismOptions();

        Assert.Equal(40, options.CentreSnapMs);
        Assert.Equal(120, options.CentreDwellMs);
    }

    [Fact]
    public void Held_lock_defaults_are_pinned()
    {
        var options = new MagnetismOptions();

        Assert.Equal(0.005, options.HoldNudgeCap);
        Assert.Equal(0.002, options.HoldGainPerMs);
        Assert.Equal(0.25, options.HoldSmoothSec);
        Assert.Equal(120, options.SeekDetectMs);
        Assert.Equal(100, options.HoldBreakMs);
        Assert.Equal(1.0 / 127, options.TempoUnlockDeadZone);
    }

    [Fact]
    public void Existing_defaults_are_pinned()
    {
        var options = new MagnetismOptions();

        Assert.Equal(0.04, options.BpmEligibilityTolerance);
        Assert.Equal(TimeSpan.FromMilliseconds(150), options.JogIdleForQuantize);
        Assert.Equal(TimeSpan.FromSeconds(2), options.JogRecencyForQuantize);
    }
}
