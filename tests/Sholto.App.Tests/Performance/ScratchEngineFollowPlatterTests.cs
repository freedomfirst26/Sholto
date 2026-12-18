using Sholto.App;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>Releasing the platter while it still spins: the audio keeps following the platter (playback suspended)
/// until its speed settles, then hands back with no jump.</summary>
public class ScratchEngineFollowPlatterTests
{
    private const double Frame = 1.0 / 60.0;
    private static readonly DateTime T0 = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Follow_options_default_values_are_pinned()
    {
        var o = new ScratchOptions();
        Assert.True(o.FollowPlatterAfterRelease);
        Assert.Equal(0.10, o.FollowForwardBand);
        Assert.Equal(0.05, o.FollowStopSpeed);
        Assert.Equal(0.04, o.FollowSettleSec);
    }

    [Fact]
    public void Lifting_a_hand_off_an_active_platter_starts_following_and_touching_stops_it()
    {
        var rig = new PerformanceRig();
        var st = rig.Scratch.StateOf(0);
        st.Active = true;
        st.Touching = true;

        rig.Scratch.Touch(0, false, false);
        Assert.True(st.Following);

        rig.Scratch.Touch(0, true, false);
        Assert.False(st.Following);
    }

    [Fact]
    public void A_fast_backspin_after_release_keeps_following_the_platter_not_resuming_playback()
    {
        var rig = new PerformanceRig();
        var st = rig.Scratch.StateOf(0);
        var now = T0;
        st.Active = true;
        st.WasPlaying = true;
        st.Following = true;
        st.Velocity = -5;
        st.LastFlushAt = now;

        for (int f = 0; f < 10; f++)
        {
            // Ticks arrive at -5x platter speed; fed straight into the state so the test owns the clock.
            st.TickAccum += -5.0 * Frame;
            now = now.AddSeconds(Frame);
            st.LastTickAt = now;
            rig.Scratch.Tick(0, now);
        }

        Assert.True(st.Active);
        Assert.True(st.Following);
        Assert.True(st.Velocity < -1);
    }

    [Fact]
    public void A_platter_that_stops_after_release_hands_back_to_playback()
    {
        var rig = new PerformanceRig();
        var st = rig.Scratch.StateOf(0);
        var now = T0;
        st.Active = true;
        st.WasPlaying = false;
        st.Following = true;
        st.Velocity = 0;
        st.LastFlushAt = now;

        for (int f = 0; f < 10 && st.Active; f++)
        {
            now = now.AddSeconds(Frame);
            st.LastTickAt = now;   // ticks still arriving, all zero-speed
            rig.Scratch.Tick(0, now);
        }

        Assert.False(st.Active);
        Assert.False(st.Following);
    }
}
