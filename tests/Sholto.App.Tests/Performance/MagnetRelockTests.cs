using Sholto.App.Performance;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>The magnet re-locks after a break while the decks are in time, a one-step fader wobble does not break it, the
/// half-bar alignment factor, and BEAT SYNC that does not drift or seek needlessly.</summary>
public class MagnetRelockTests
{
    private const double Bar = 4 * 60.0 / 128;

    [Fact]
    public void Lock_re_engages_after_a_jog_touch_while_the_decks_stay_in_time()
    {
        var s = new MagnetSim(128, 30.0, 128, 30.020);
        s.Run(1);
        Assert.True(s.M.IsLocked);

        for (int i = 0; i < 5; i++) { s.Jog(2, 0.003); s.Step(); }
        Assert.False(s.M.IsLocked);

        s.Run(5);
        Assert.True(s.M.IsLocked);
    }

    [Fact]
    public void Lock_re_engages_after_a_fader_move_while_the_decks_stay_in_time()
    {
        var s = new MagnetSim(128, 30.0, 128, 30.020);
        s.D1.Session.SetTempoPosition(0.5);
        s.Run(1);
        Assert.True(s.M.IsLocked);

        s.D1.Session.SetTempoPosition(0.5 + 5 / 127.0);
        s.Step();
        Assert.False(s.M.IsLocked);

        s.D1.Session.SetTempoPosition(0.5);
        s.Run(5);
        Assert.True(s.M.IsLocked);
    }

    [Fact]
    public void A_one_step_fader_wobble_does_not_break_the_lock()
    {
        var s = new MagnetSim(128, 30.0, 128, 30.020);
        s.D2.Session.SetTempoPosition(33 / 127.0);
        // (deck 1 is the follower here: it is further from its own bar line)
        s.D1.Session.SetTempoPosition(33 / 127.0);
        s.Run(1);
        Assert.True(s.M.IsLocked);

        s.D1.Session.SetTempoPosition(34 / 127.0);
        s.Step();
        Assert.True(s.M.IsLocked);
        s.D1.Session.SetTempoPosition(33 / 127.0);
        s.Run(2);
        Assert.True(s.M.IsLocked);
    }

    [Fact]
    public void The_first_fader_message_after_a_lock_is_a_baseline_not_a_move()
    {
        var s = new MagnetSim(128, 30.0, 128, 30.020);
        s.Run(1);
        Assert.True(s.M.IsLocked);

        s.D1.Session.SetTempoPosition(0.5);
        s.Run(2);
        Assert.True(s.M.IsLocked);
    }

    [Fact]
    public void Factor_uses_the_bar_phase_error_so_decks_straddling_a_bar_line_still_count_as_close()
    {
        // 0.48 and 0.52 of a bar are 0.16 beat apart (across the half-bar point); per-deck distance to the own nearest downbeat said 0.96 bar.
        double start = 0.5 + 10 * Bar;
        var s = new MagnetSim(128, start + 0.48 * Bar, 128, start + 0.52 * Bar);

        Assert.True(s.M.Factor() > 0.5);
    }

    [Fact]
    public void Repeated_beat_sync_with_the_other_deck_paused_matches_tempo_but_never_moves_the_playhead()
    {
        var s = new MagnetSim(128, 30.0, 124, 20.3);
        ((ScriptedPorts)s.D1.Ports).Spy.Pause();

        for (int i = 0; i < 20; i++) { Assert.True(s.M.SyncTo(1)); s.Step(); }

        Assert.Empty(s.Seeks);
        Assert.False(s.M.IsLocked);
        Assert.Equal(s.D1.Session.EffectiveBpm, s.D2.Session.EffectiveBpm, 3);
    }

    [Fact]
    public void Repeated_beat_sync_while_playing_seeks_once()
    {
        var s = new MagnetSim(128, 30.0, 124, 20.3);
        s.Run(0.2);
        for (int i = 0; i < 20; i++) { s.M.SyncTo(1); s.Step(); s.Step(); }

        Assert.True(s.Seeks.Count <= 1);
        Assert.True(Math.Abs(s.ErrMs()) < 5);
    }

    [Theory]
    [InlineData(0.55, 0.45, 0.1)]
    [InlineData(0.45, 0.55, -0.1)]
    public void An_out_of_phase_beat_sync_takes_the_shortest_way(double refPhase, double adjPhase, double expectedBars)
    {
        double start = 0.5 + 10 * Bar;
        var s = new MagnetSim(128, start + refPhase * Bar, 128, start + adjPhase * Bar);

        s.M.SyncTo(1);

        Assert.Single(s.Seeks);
        Assert.Equal(expectedBars * Bar, s.Seeks[0].sec, 3);
    }
}
