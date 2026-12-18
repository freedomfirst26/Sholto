using Sholto.App;
using Sholto.App.Performance;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>The platter maps 1:1 to the audio: one revolution (2048 top-surface ticks) moves one virtual-vinyl revolution
/// at 33⅓ rpm (1.8 s of audio), with no gain on the way and no momentum added on release.</summary>
public class ScratchEngineNaturalMappingTests
{
    private const double Frame = 1.0 / 60.0;
    private const int TicksPerRevolution = 2048;
    private const double RevolutionSeconds = 1.8;

    [Fact]
    public void One_revolution_of_ticks_is_one_vinyl_revolution_of_audio()
    {
        var options = new ScratchOptions();
        Assert.Equal(TicksPerRevolution, options.PlatterTicksPerRevolution);
        Assert.Equal(RevolutionSeconds, options.VinylRevolutionSeconds, 9);
        Assert.Equal(RevolutionSeconds, options.ScratchSecsPerTick * TicksPerRevolution, 9);
    }

    [Fact]
    public void A_platter_turning_at_33_rpm_plays_at_exactly_unity_and_covers_one_revolution_of_audio()
    {
        var rig = new PerformanceRig();
        var st = rig.Scratch.StateOf(0);
        var now = new DateTime(2026, 10, 5, 12, 0, 0, DateTimeKind.Utc);
        st.Active = true;
        st.Touching = true;
        st.Velocity = 1.0;
        st.LastFlushAt = now;

        int frames = (int)Math.Round(RevolutionSeconds / Frame);   // 108 frames = one revolution
        double audioSeconds = 0;
        double delivered = 0;
        for (int f = 0; f < frames; f++)
        {
            double due = (double)TicksPerRevolution * (f + 1) / frames;
            int ticks = (int)Math.Floor(due) - (int)Math.Floor(delivered);
            delivered += ticks;
            rig.Scratch.Turn(0, ticks);
            now = now.AddSeconds(Frame);
            rig.Scratch.Tick(0, now);
            audioSeconds += st.Velocity * Frame;
        }

        Assert.Equal(1.0, st.Velocity, 1);
        Assert.InRange(audioSeconds, RevolutionSeconds * 0.98, RevolutionSeconds * 1.02);
    }

    [Fact]
    public void Letting_go_adds_no_momentum_and_the_deck_resumes_at_its_own_speed()
    {
        var rig = new PerformanceRig();
        var st = rig.Scratch.StateOf(0);
        var now = new DateTime(2026, 10, 5, 12, 0, 0, DateTimeKind.Utc);
        st.Active = true;
        st.Touching = false;
        st.WasPlaying = false;
        st.Velocity = -10;           // a hard backspin when the hand leaves
        st.LastTickAt = DateTime.MinValue;
        st.LastFlushAt = now;

        rig.Scratch.Tick(0, now.AddSeconds(Frame));

        Assert.False(st.Active);     // straight back to rest: no coast, no launch, no overshoot
    }
}
