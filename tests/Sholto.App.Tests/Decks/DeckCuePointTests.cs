using Sholto.App.Decks;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>The transport CUE button through real sessions: set, preview, return, default, persistence and light.</summary>
public class DeckCuePointTests
{
    private readonly HotCueRig _rig = new();
    private readonly RecordingHandler<DeckCuePointChanged> _positions = new();
    private readonly RecordingHandler<DeckCueLightChanged> _lights = new();

    public DeckCuePointTests()
    {
        _rig.Bus.Subscribe(_positions);
        _rig.Bus.Subscribe(_lights);
        _rig.CuePoint.Attach(_rig.CueStore);
    }

    private void SetCueAt(double playheadSec)
    {
        _rig.Park(playheadSec);
        _rig.CuePoint.Press(0, true);
        _rig.CuePoint.Press(0, false);
    }

    [Fact]
    public void Press_paused_away_from_the_cue_point_sets_it_snapped_to_the_beat_and_saves_it()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10.1);

        _rig.CuePoint.Press(0, true);

        Assert.Equal(10.0, _positions.Received[^1].PositionSec!.Value, 6);
        Assert.Equal(["set 10"], _rig.CueStore.Calls);
        Assert.False(_rig.Deck1.IsPlaying);
    }

    [Fact]
    public void Hold_on_a_fresh_track_plays_from_the_default_cue_and_release_returns_and_pauses()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 0);
        double cue = _rig.Deck1.SectionGrid.FirstDownbeatSec;

        _rig.CuePoint.Press(0, true);
        Assert.True(_rig.Deck1.IsPlaying);
        Assert.Equal(cue, _rig.Deck1.PlaybackSeconds, 6);
        Assert.Empty(_rig.CueStore.Calls);   // no cue was set: the default stands

        _rig.Park(cue + 2.3);
        _rig.CuePoint.Press(0, false);

        Assert.False(_rig.Deck1.IsPlaying);
        Assert.Equal(cue, _rig.Deck1.PlaybackSeconds, 6);
    }

    [Fact]
    public void Play_pressed_while_holding_cue_on_a_fresh_track_keeps_playing_after_release()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 0);
        _rig.CuePoint.Press(0, true);

        Assert.True(_rig.CuePoint.LatchPreview(0));
        _rig.Park(5);
        _rig.CuePoint.Press(0, false);

        Assert.True(_rig.Deck1.IsPlaying);
        Assert.Equal(5, _rig.Deck1.PlaybackSeconds, 6);
    }

    [Fact]
    public void With_no_cue_point_set_the_default_is_the_first_downbeat()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10);

        _rig.Clock.Tick();

        Assert.Equal(_rig.Deck1.SectionGrid.FirstDownbeatSec, _positions.Received[^1].PositionSec!.Value, 6);
    }

    [Fact]
    public void Press_paused_on_the_cue_point_plays_while_held_then_returns_and_pauses()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10);
        SetCueAt(10);

        _rig.CuePoint.Press(0, true);
        Assert.True(_rig.Deck1.IsPlaying);

        _rig.Park(12.3);   // played on a little
        _rig.CuePoint.Press(0, false);

        Assert.False(_rig.Deck1.IsPlaying);
        Assert.Equal(10, _rig.Deck1.PlaybackSeconds, 6);
    }

    [Fact]
    public void Play_pressed_while_previewing_keeps_the_deck_playing_after_release()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10);
        SetCueAt(10);
        _rig.CuePoint.Press(0, true);

        Assert.True(_rig.CuePoint.LatchPreview(0));
        _rig.Park(12.3);
        _rig.CuePoint.Press(0, false);

        Assert.True(_rig.Deck1.IsPlaying);
        Assert.Equal(12.3, _rig.Deck1.PlaybackSeconds, 6);
        Assert.False(_rig.CuePoint.LatchPreview(0));
    }

    [Fact]
    public void Press_while_playing_jumps_back_to_the_cue_point_and_pauses()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10);
        SetCueAt(10);
        _rig.Park(30);
        _rig.SetPlaying(true);

        _rig.CuePoint.Press(0, true);
        _rig.CuePoint.Press(0, false);

        Assert.False(_rig.Deck1.IsPlaying);
        Assert.Equal(10, _rig.Deck1.PlaybackSeconds, 6);
    }

    [Fact]
    public void The_cue_point_is_read_back_when_the_track_is_loaded_again()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10);
        SetCueAt(10);

        _rig.Load(HotCueRig.Bravo, playheadSec: 0);
        _rig.Load(HotCueRig.Alpha, playheadSec: 0);
        _rig.Clock.Tick();

        Assert.Equal(10, _positions.Received[^1].PositionSec!.Value, 6);
    }

    [Fact]
    public void The_light_is_lit_at_the_cue_point_blinks_away_from_it_and_is_dark_while_playing()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10);
        SetCueAt(10);
        _rig.Clock.Tick();
        Assert.True(_lights.Received[^1].On);

        _rig.Park(20);
        _rig.Clock.Tick();
        bool first = _lights.Received[^1].On;
        _rig.Clock.Advance(TimeSpan.FromMilliseconds(new CuePointOptions().BlinkHalfPeriodMs));
        _rig.Clock.Tick();
        Assert.NotEqual(first, _lights.Received[^1].On);

        _rig.SetPlaying(true);
        _rig.Clock.Tick();
        Assert.False(_lights.Received[^1].On);
    }

    [Fact]
    public void Press_with_no_track_loaded_does_nothing()
    {
        _rig.CuePoint.Press(0, true);
        _rig.CuePoint.Press(0, false);

        Assert.Empty(_rig.CueStore.Calls);
        Assert.False(_rig.Deck1.IsPlaying);
    }
}
