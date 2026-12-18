using Sholto.Data;
using Sholto.Interface.Controller;
using Sholto.Interface.Controller.Gestures;
using Xunit;

namespace Sholto.Interface.Controller.Tests;

public class GestureRecognizerTests
{
    private readonly IGestureCatalog _catalog = new GestureCatalog();

    private static readonly DateTime T0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static (GestureRecognizer r, Func<ControllerEvent, Gesture?> go) New()
    {
        var r = new GestureRecognizer();
        return (r, evt => r.Recognize(evt, T0));
    }

    [Fact]
    public void Play_press_is_a_per_deck_gesture()
    {
        var (_, go) = New();
        var g = go(new ControllerEvent.PlayPressed(1));
        Assert.NotNull(g);
        Assert.Equal(GestureIds.PlayPress, g.Value.Id);
        Assert.Equal(1, g.Value.Deck);
    }

    [Fact]
    public void Shift_is_tracked_and_reported_as_its_own_gesture()
    {
        var (r, go) = New();
        var g = go(new ControllerEvent.DeckShift(0, Pressed: true));
        Assert.Equal(GestureIds.ShiftHold, g!.Value.Id);
        Assert.True(r.IsShiftHeld(0));
        Assert.False(r.IsShiftHeld(1));

        go(new ControllerEvent.DeckShift(0, Pressed: false));
        Assert.False(r.IsShiftHeld(0));
    }

    [Fact]
    public void Transport_cue_is_plain_or_restart_depending_on_the_wire_flag()
    {
        var (_, go) = New();
        Assert.Equal(GestureIds.CueTransportPlain,
            go(new ControllerEvent.TransportCuePressed(0, Shifted: false))!.Value.Id);
        Assert.Equal(GestureIds.CueTransportRestart,
            go(new ControllerEvent.TransportCuePressed(0, Shifted: true))!.Value.Id);
    }

    [Fact]
    public void Transport_cue_also_restarts_when_shift_is_held_but_the_wire_says_plain()
    {
        // Fallback for a firmware that sends plain CUE with Shift held, matching
        // the existing Orchestrator behaviour we are replacing.
        var (_, go) = New();
        go(new ControllerEvent.DeckShift(0, Pressed: true));
        Assert.Equal(GestureIds.CueTransportRestart,
            go(new ControllerEvent.TransportCuePressed(0, Shifted: false))!.Value.Id);
    }

    [Fact]
    public void Shift_on_one_deck_does_not_change_the_other_decks_cue()
    {
        var (_, go) = New();
        go(new ControllerEvent.DeckShift(0, Pressed: true));
        Assert.Equal(GestureIds.CueTransportPlain,
            go(new ControllerEvent.TransportCuePressed(1, Shifted: false))!.Value.Id);
    }

    [Theory]
    [InlineData(0, GestureIds.PadStemDrums)]
    [InlineData(1, GestureIds.PadStemVocals)]
    [InlineData(2, GestureIds.PadStemInstrumental)]
    public void Stem_pads_map_to_one_gesture_each(int group, string expected)
    {
        var (_, go) = New();
        Assert.Equal(expected, go(new ControllerEvent.StemToggle(0, group))!.Value.Id);
    }

    [Fact]
    public void Pad_page_selection_maps_to_the_mode_gesture()
    {
        var (_, go) = New();
        var g = go(new ControllerEvent.PadPageSelected(1, PadPage.PadFx1))!.Value;
        Assert.Equal(GestureIds.PadModePadFx1, g.Id);
        Assert.Equal(1, g.Deck);
        Assert.Equal(GestureIds.PadModeHotCue,
            go(new ControllerEvent.PadPageSelected(0, PadPage.HotCue))!.Value.Id);
        Assert.Equal(GestureIds.PadModeBeatJump,
            go(new ControllerEvent.PadPageSelected(0, PadPage.BeatJump))!.Value.Id);
        Assert.Equal(GestureIds.PadModeSampler,
            go(new ControllerEvent.PadPageSelected(0, PadPage.Sampler))!.Value.Id);
    }

    [Fact]
    public void Hot_cue_pads_press_and_release_are_one_gesture_and_wire_shifted_press_deletes()
    {
        var (_, go) = New();
        Assert.Equal(GestureIds.PadHotCuePress, go(new ControllerEvent.HotCuePad(0, 1, false, true))!.Value.Id);
        Assert.Equal(GestureIds.PadHotCuePress, go(new ControllerEvent.HotCuePad(0, 1, false, false))!.Value.Id);
        Assert.Equal(GestureIds.PadHotCueDelete, go(new ControllerEvent.HotCuePad(0, 1, true, true))!.Value.Id);
        Assert.Null(go(new ControllerEvent.HotCuePad(0, 1, true, false)));
    }

    [Fact]
    public void Shift_held_on_that_deck_turns_a_plain_hot_cue_press_into_a_delete()
    {
        var (_, go) = New();
        go(new ControllerEvent.DeckShift(0, Pressed: true));

        Assert.Equal(GestureIds.PadHotCueDelete, go(new ControllerEvent.HotCuePad(0, 4, false, true))!.Value.Id);
        Assert.Equal(GestureIds.PadHotCuePress, go(new ControllerEvent.HotCuePad(1, 4, false, true))!.Value.Id);
        // The release of a press that began before Shift went down must still end it.
        Assert.Equal(GestureIds.PadHotCuePress, go(new ControllerEvent.HotCuePad(0, 4, false, false))!.Value.Id);
    }

    [Fact]
    public void Beat_jump_and_solo_pads_map_to_their_gestures()
    {
        var (_, go) = New();
        Assert.Equal(GestureIds.PadBeatJump, go(new ControllerEvent.BeatJumpPad(0, 0, -16, false))!.Value.Id);
        Assert.Equal(GestureIds.PadStemSoloDrums, go(new ControllerEvent.StemSolo(0, 0))!.Value.Id);
        Assert.Equal(GestureIds.PadStemSoloVocals, go(new ControllerEvent.StemSolo(0, 1))!.Value.Id);
        Assert.Equal(GestureIds.PadStemSoloInstrumental, go(new ControllerEvent.StemSolo(0, 2))!.Value.Id);
    }

    [Fact]
    public void Shift_beat_jump_pad_seven_halves_eight_doubles_and_one_to_six_mean_nothing()
    {
        var (_, go) = New();
        double[] beats = [-16, 16, -32, 32, -64, 64, -128, 128];
        for (var pad = 0; pad < 6; pad++)
            Assert.Null(go(new ControllerEvent.BeatJumpPad(1, pad, beats[pad], true)));

        var halve = go(new ControllerEvent.BeatJumpPad(1, 6, -128, true))!.Value;
        var grow = go(new ControllerEvent.BeatJumpPad(1, 7, 128, true))!.Value;

        Assert.Equal((GestureIds.PadBeatJumpHalve, 1), (halve.Id, halve.Deck));
        Assert.Equal((GestureIds.PadBeatJumpDouble, 1), (grow.Id, grow.Deck));
    }

    [Fact]
    public void Held_shift_makes_a_plain_beat_jump_pad_note_shifted_on_that_deck_only()
    {
        var (_, go) = New();
        go(new ControllerEvent.DeckShift(0, Pressed: true));

        Assert.Equal(GestureIds.PadBeatJumpHalve, go(new ControllerEvent.BeatJumpPad(0, 6, -128, false))!.Value.Id);
        Assert.Equal(GestureIds.PadBeatJumpDouble, go(new ControllerEvent.BeatJumpPad(0, 7, 128, false))!.Value.Id);
        Assert.Null(go(new ControllerEvent.BeatJumpPad(0, 2, -2, false)));
        Assert.Equal(GestureIds.PadBeatJump, go(new ControllerEvent.BeatJumpPad(1, 6, -128, false))!.Value.Id);
    }

    [Fact]
    public void With_shift_held_the_beat_arrows_nudge_the_grid_by_sign_and_stay_deckless()
    {
        var (_, go) = New();
        go(new ControllerEvent.DeckShift(1, Pressed: true));
        var back = go(new ControllerEvent.NudgeGrid(-1, -1))!.Value;
        Assert.Equal(GestureIds.GridNudgeBack, back.Id);
        Assert.Equal(-1, back.Deck);
        Assert.Equal(GestureIds.GridNudgeForward, go(new ControllerEvent.NudgeGrid(-1, +1))!.Value.Id);
    }

    [Fact]
    public void Without_shift_the_beat_arrows_shorten_and_lengthen_the_beat_effect()
    {
        var (_, go) = New();
        Assert.Equal(GestureIds.BeatFxShorter, go(new ControllerEvent.NudgeGrid(-1, -1))!.Value.Id);
        Assert.Equal(GestureIds.BeatFxLonger, go(new ControllerEvent.NudgeGrid(-1, +1))!.Value.Id);

        go(new ControllerEvent.DeckShift(0, Pressed: true));
        go(new ControllerEvent.DeckShift(0, Pressed: false));
        Assert.Equal(GestureIds.BeatFxLonger, go(new ControllerEvent.NudgeGrid(-1, +1))!.Value.Id);
    }

    [Fact]
    public void Trans_pad_is_its_own_gesture()
    {
        var (_, go) = New();
        Assert.Equal(GestureIds.PadTrans, go(new ControllerEvent.TransHold(0, true))!.Value.Id);
    }

    [Fact]
    public void Cue_presses_map_to_the_toggle_gestures()
    {
        var (_, go) = New();
        var cue = go(new ControllerEvent.CueToggle(1))!.Value;
        Assert.Equal(GestureIds.CueHeadphoneToggle, cue.Id);
        Assert.Equal(1, cue.Deck);
        Assert.Equal(GestureIds.MasterCueToggle, go(new ControllerEvent.MasterCuePressed())!.Value.Id);
    }

    [Fact]
    public void The_source_event_travels_with_the_gesture()
    {
        var (_, go) = New();
        var evt = new ControllerEvent.PlayPressed(1);
        Assert.Same(evt, go(evt)!.Value.Source);
    }

    [Fact]
    public void Eq_is_a_plain_turn_until_the_deck_shift_is_held()
    {
        var (_, go) = New();
        Assert.Equal(GestureIds.EqTurn,
            go(new ControllerEvent.EqMoved(0, EqBand.High, 0.7))!.Value.Id);

        go(new ControllerEvent.DeckShift(0, true));
        var stem = go(new ControllerEvent.EqMoved(0, EqBand.High, 0.7))!.Value;
        Assert.Equal(GestureIds.EqStemLevelTurn, stem.Id);
        Assert.Equal(0, stem.Deck);

        go(new ControllerEvent.DeckShift(0, false));
        Assert.Equal(GestureIds.EqTurn,
            go(new ControllerEvent.EqMoved(0, EqBand.High, 0.7))!.Value.Id);
    }

    [Fact]
    public void Either_decks_shift_turns_any_decks_eq_into_stem_levels()
    {
        var (_, go) = New();
        go(new ControllerEvent.DeckShift(0, true));
        var stem = go(new ControllerEvent.EqMoved(1, EqBand.Low, 0.2))!.Value;
        Assert.Equal(GestureIds.EqStemLevelTurn, stem.Id);
        Assert.Equal(1, stem.Deck);
    }

    [Fact]
    public void Releasing_one_shift_keeps_the_stem_fade_while_the_other_is_held()
    {
        var (_, go) = New();
        go(new ControllerEvent.DeckShift(0, true));
        go(new ControllerEvent.DeckShift(1, true));
        go(new ControllerEvent.DeckShift(0, false));
        Assert.Equal(GestureIds.EqStemLevelTurn,
            go(new ControllerEvent.EqMoved(0, EqBand.High, 0.7))!.Value.Id);
        go(new ControllerEvent.DeckShift(1, false));
        Assert.Equal(GestureIds.EqTurn,
            go(new ControllerEvent.EqMoved(0, EqBand.High, 0.7))!.Value.Id);
    }

    [Fact]
    public void Global_controls_are_deckless()
    {
        var (_, go) = New();
        Assert.Equal(-1, go(new ControllerEvent.CrossfaderMoved(0.5))!.Value.Deck);
        Assert.Equal(-1, go(new ControllerEvent.BrowseRotated(3))!.Value.Deck);
    }

    [Fact]
    public void Faders_and_knobs_map_to_their_own_gestures()
    {
        var (_, go) = New();
        Assert.Equal(GestureIds.VolumeMove, go(new ControllerEvent.ChannelVolumeMoved(0, 0.8))!.Value.Id);
        Assert.Equal(GestureIds.TempoMove,  go(new ControllerEvent.TempoMoved(1, 0.5))!.Value.Id);
        Assert.Equal(GestureIds.FilterTurn, go(new ControllerEvent.FilterMoved(0, 0.3))!.Value.Id);
        Assert.Equal(GestureIds.CrossfaderMove, go(new ControllerEvent.CrossfaderMoved(0.1))!.Value.Id);
        Assert.Equal(GestureIds.BrowseTurn, go(new ControllerEvent.BrowseRotated(-2))!.Value.Id);
    }

    [Fact]
    public void A_short_browse_press_resolves_on_release()
    {
        var r = new GestureRecognizer();
        Assert.Null(r.Recognize(new ControllerEvent.BrowsePressed(), T0));
        Assert.Empty(r.Tick(T0.AddMilliseconds(500)));

        var g = r.Recognize(new ControllerEvent.BrowseReleased(), T0.AddMilliseconds(500));
        Assert.Equal(GestureIds.BrowsePressShort, g!.Value.Id);
    }

    [Fact]
    public void A_long_browse_press_fires_while_still_held()
    {
        var r = new GestureRecognizer();
        r.Recognize(new ControllerEvent.BrowsePressed(), T0);

        Assert.Empty(r.Tick(T0.AddMilliseconds(999)));
        var due = r.Tick(T0.AddMilliseconds(1000));
        Assert.Single(due);
        Assert.Equal(GestureIds.BrowsePressHold, due[0].Id);
    }

    [Fact]
    public void The_hold_fires_once_only_and_the_release_adds_nothing()
    {
        var r = new GestureRecognizer();
        r.Recognize(new ControllerEvent.BrowsePressed(), T0);
        Assert.Single(r.Tick(T0.AddSeconds(1)));
        Assert.Empty(r.Tick(T0.AddSeconds(2)));
        Assert.Null(r.Recognize(new ControllerEvent.BrowseReleased(), T0.AddSeconds(3)));
    }

    [Fact]
    public void A_repeated_press_while_held_does_not_restart_the_clock()
    {
        // Some firmwares retransmit NoteOn while a button is held. The existing
        // Orchestrator guards against this ("leave a running timer be") and so must we,
        // or the hold would never become due.
        var r = new GestureRecognizer();
        r.Recognize(new ControllerEvent.BrowsePressed(), T0);
        r.Recognize(new ControllerEvent.BrowsePressed(), T0.AddMilliseconds(600));
        Assert.Single(r.Tick(T0.AddMilliseconds(1000)));
    }

    [Fact]
    public void The_side_ring_is_always_a_fine_nudge_even_with_shift_held()
    {
        var (_, go) = New();
        Assert.Equal(GestureIds.JogRingTurn,
            go(new ControllerEvent.JogRotated(0, 3, JogSource.SideRing))!.Value.Id);

        go(new ControllerEvent.DeckShift(0, Pressed: true));
        Assert.Equal(GestureIds.JogRingTurn,
            go(new ControllerEvent.JogRotated(0, 3, JogSource.SideRing))!.Value.Id);
    }

    [Fact]
    public void The_top_platter_becomes_a_search_while_that_decks_shift_is_held()
    {
        var (_, go) = New();
        Assert.Equal(GestureIds.JogTopTurn,
            go(new ControllerEvent.JogRotated(0, 3, JogSource.TopPlatter))!.Value.Id);

        go(new ControllerEvent.DeckShift(0, Pressed: true));
        Assert.Equal(GestureIds.JogTopShiftTurn,
            go(new ControllerEvent.JogRotated(0, 3, JogSource.TopPlatter))!.Value.Id);

        // The other deck's platter is unaffected by deck 0's Shift.
        Assert.Equal(GestureIds.JogTopTurn,
            go(new ControllerEvent.JogRotated(1, 3, JogSource.TopPlatter))!.Value.Id);
    }

    [Fact]
    public void Platter_touch_is_tracked_so_the_faceplate_can_show_the_scratch_layer()
    {
        var (r, go) = New();
        Assert.Equal(GestureIds.JogTopTouch,
            go(new ControllerEvent.JogTouch(1, Touching: true))!.Value.Id);
        Assert.True(r.IsPlatterTouched(1));
        Assert.False(r.IsPlatterTouched(0));

        go(new ControllerEvent.JogTouch(1, Touching: false));
        Assert.False(r.IsPlatterTouched(1));
    }

    [Fact]
    public void The_jog_delta_survives_on_the_source_event()
    {
        var (_, go) = New();
        var g = go(new ControllerEvent.JogRotated(0, -7, JogSource.TopPlatter))!.Value;
        var src = Assert.IsType<ControllerEvent.JogRotated>(g.Source);
        Assert.Equal(-7, src.Delta);
    }

    [Fact]
    public void Every_declared_id_is_reachable_from_some_event()
    {
        // Guards against an id that exists in GestureIds but that nothing can emit —
        // the Faceplate would then carry a description no one ever sees.
        var r = new GestureRecognizer();
        var seen = new HashSet<string>();
        void Feed(ControllerEvent e)
        {
            var g = r.Recognize(e, T0);
            if (g is { } gesture) seen.Add(gesture.Id);
        }

        Feed(new ControllerEvent.PlayPressed(0));
        Feed(new ControllerEvent.TransportCuePressed(0, false));
        Feed(new ControllerEvent.TransportCuePressed(0, true));
        Feed(new ControllerEvent.CueToggle(0));
        Feed(new ControllerEvent.MasterCuePressed());
        Feed(new ControllerEvent.BeatSyncPressed(0));
        Feed(new ControllerEvent.CycleTempoRange(0));
        Feed(new ControllerEvent.LoadToDeck(0));
        Feed(new ControllerEvent.JogRotated(0, 1, JogSource.TopPlatter));
        Feed(new ControllerEvent.JogRotated(0, 1, JogSource.SideRing));
        Feed(new ControllerEvent.JogTouch(0, true));
        Feed(new ControllerEvent.EqMoved(0, EqBand.High, 0.5));
        Feed(new ControllerEvent.FilterMoved(0, 0.5));
        Feed(new ControllerEvent.TrimMoved(0, 0.5));
        Feed(new ControllerEvent.ChannelVolumeMoved(0, 0.5));
        Feed(new ControllerEvent.TempoMoved(0, 0.5));
        Feed(new ControllerEvent.CrossfaderMoved(0.5));
        Feed(new ControllerEvent.StemToggle(0, 0));
        Feed(new ControllerEvent.StemToggle(0, 1));
        Feed(new ControllerEvent.StemToggle(0, 2));
        Feed(new ControllerEvent.EchoHold(0, true));
        Feed(new ControllerEvent.RollHold(0, true));
        Feed(new ControllerEvent.CrushHold(0, true));
        Feed(new ControllerEvent.TransHold(0, true));
        Feed(new ControllerEvent.PadPageSelected(0, PadPage.HotCue));
        Feed(new ControllerEvent.PadPageSelected(0, PadPage.PadFx1));
        Feed(new ControllerEvent.PadPageSelected(0, PadPage.BeatJump));
        Feed(new ControllerEvent.PadPageSelected(0, PadPage.Sampler));
        Feed(new ControllerEvent.HotCuePad(0, 0, false, true));
        Feed(new ControllerEvent.HotCuePad(0, 0, true, true));
        Feed(new ControllerEvent.BeatJumpPad(0, 0, -16, false));
        Feed(new ControllerEvent.BeatJumpPad(0, 6, -128, true));
        Feed(new ControllerEvent.BeatJumpPad(0, 7, 128, true));
        Feed(new ControllerEvent.StemSolo(0, 0));
        Feed(new ControllerEvent.StemSolo(0, 1));
        Feed(new ControllerEvent.StemSolo(0, 2));
        Feed(new ControllerEvent.BeatLoopToggle(0, 4));
        Feed(new ControllerEvent.BeatLoopHalve(0));
        Feed(new ControllerEvent.BeatLoopDouble(0));
        Feed(new ControllerEvent.NudgeGrid(-1, -1));
        Feed(new ControllerEvent.NudgeGrid(-1, +1));
        Feed(new ControllerEvent.BrowseRotated(1));
        Feed(new ControllerEvent.DeckShift(0, true));
        Feed(new ControllerEvent.NudgeGrid(-1, -1));   // with Shift: the grid nudge
        Feed(new ControllerEvent.NudgeGrid(-1, +1));
        Feed(new ControllerEvent.EqMoved(0, EqBand.High, 0.5));   // now the stem variant
        Feed(new ControllerEvent.JogRotated(0, 1, JogSource.TopPlatter)); // now the shift variant
        Feed(new ControllerEvent.DeckShift(0, false));
        Feed(new ControllerEvent.BrowsePressed());
        Feed(new ControllerEvent.BrowseReleased());
        r.Recognize(new ControllerEvent.BrowsePressed(), T0);
        foreach (var g in r.Tick(T0.AddSeconds(2))) seen.Add(g.Id);

        Assert.Empty(_catalog.All.Except(seen));
    }
}
