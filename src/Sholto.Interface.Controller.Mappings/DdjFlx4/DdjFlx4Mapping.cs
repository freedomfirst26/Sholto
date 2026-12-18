using Sholto.Data;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Mappings.DdjFlx4;

/// <summary>
/// Pioneer DDJ-FLX4 mapping. All channel numbers are raw MIDI wire values.
///
/// Channels observed:
///   1 / 2    Deck 1 / Deck 2 transport + jog wheels + channel faders
///   7        Top scroll-wheel cluster, crossfader, LOAD 1 / LOAD 2 buttons
///   8 / 10   Deck 1 / Deck 2 pads
///   9 / 11   Deck 1 / Deck 2 pads with Shift held (same notes); 11 also carries the legacy big browse
///            rotary on some firmwares
///
/// Every wire number lives in <see cref="DdjFlx4Options"/> (defaults match the
/// values documented above/inline) so this class holds only translation logic.
/// </summary>
public sealed class DdjFlx4Mapping : IControllerMapping
{
    private const int PadsPerPage = 8;
    private const int PadPageCount = 8;

    private readonly DdjFlx4Options _o;

    public DdjFlx4Mapping(DdjFlx4Options? options = null) => _o = options ?? new DdjFlx4Options();

    public string DeviceNameMatch => _o.DeviceNameMatch;

    public IReadOnlyList<string> AudioDeviceNameMatches => _o.AudioDeviceNameMatches;

    public ControllerEvent? Translate(NoteEvent msg)
    {
        // Browse / song-select needs both edges so the App can detect a long-press
        // (hold to re-analyze the highlighted track).
        if ((msg.Channel == _o.BrowsePressChannel && msg.Key == _o.BrowsePressNote) ||
            (msg.Channel == _o.BrowsePressLegacyChannel && msg.Key == _o.BrowsePressLegacyNote))
            return msg.IsDown ? new ControllerEvent.BrowsePressed() : new ControllerEvent.BrowseReleased();

        // Per-deck Shift modifier. Both edges matter — the App needs to know
        // which deck's Shift is currently held so it can route ambiguous
        // combined events (e.g. Shift+Left arrives as ch=5 0x4A regardless of
        // which deck modified it).
        if (msg.Key == _o.DeckShiftNote && (msg.Channel == _o.Deck0Channel || msg.Channel == _o.Deck1Channel))
            return new ControllerEvent.DeckShift(Deck: msg.Channel == _o.Deck0Channel ? 0 : 1, Pressed: msg.IsDown);

        // Top-platter touch. Both edges matter — the App scratches while the
        // hand is on and releases the instant it lifts.
        if (msg.Key == _o.JogTouchNote && (msg.Channel == _o.Deck0Channel || msg.Channel == _o.Deck1Channel))
            return new ControllerEvent.JogTouch(Deck: msg.Channel == _o.Deck0Channel ? 0 : 1, Touching: msg.IsDown);

        // Pads that need both edges: the HOT CUE pads (a paused jump plays while the pad is held) and
        // PAD FX1 pads 1 to 4 (echo, roll, crush and trans, all held: on while the pad is down, off on release). These
        // checks have to sit above the press-only filter below.
        if (msg.Channel == _o.PadDeck0Channel || msg.Channel == _o.PadDeck1Channel)
        {
            int deck = msg.Channel == _o.PadDeck0Channel ? 0 : 1;
            if (msg.Key == _o.PadFx1NoteBase)
                return new ControllerEvent.EchoHold(deck, Pressed: msg.IsDown);
            if (msg.Key == _o.PadFx1NoteBase + 1)
                return new ControllerEvent.RollHold(deck, Pressed: msg.IsDown);
            if (msg.Key == _o.PadFx1NoteBase + 2)
                return new ControllerEvent.CrushHold(deck, Pressed: msg.IsDown);
            if (msg.Key == _o.PadFx1NoteBase + 3)
                return new ControllerEvent.TransHold(deck, Pressed: msg.IsDown);

            int pad = msg.Key - _o.PadNoteBase;
            if ((uint)pad < PadsPerPage)
                return new ControllerEvent.HotCuePad(deck, pad, Shifted: false, Pressed: msg.IsDown);
        }

        // CUE transport button: both edges of the plain note (it plays from the cue point while held); the Shift
        // chord arrives on its own note and only its press means anything. Above the press-only filter below.
        if ((msg.Key == _o.TransportCueNote || msg.Key == _o.ShiftCueNote)
            && (msg.Channel == _o.Deck0Channel || msg.Channel == _o.Deck1Channel))
        {
            int deck = msg.Channel == _o.Deck0Channel ? 0 : 1;
            bool shifted = msg.Key == _o.ShiftCueNote;
            if (!msg.IsDown) return shifted ? null : new ControllerEvent.TransportCuePressed(deck, false, Pressed: false);
            return new ControllerEvent.TransportCuePressed(deck, shifted);
        }

        // Shift + pad arrives on the deck's Shift pad channel with the unshifted notes (matches Mixxx's
        // DDJ-FLX4 values; not yet captured on this unit). Only Shift + HOT CUE (it deletes the cue) and
        // Shift + BEAT JUMP (pads 7 and 8 change the jump size) mean anything, and only their press; every
        // other note there is unmapped. The legacy browse press shares channel 11 and is matched first, above.
        if (msg.Channel == _o.PadShiftDeck0Channel || msg.Channel == _o.PadShiftDeck1Channel)
        {
            int deck = msg.Channel == _o.PadShiftDeck0Channel ? 0 : 1;
            // A PAD FX1 pad still held when Shift goes down releases on the Shift channel: let go of the effect.
            if (!msg.IsDown)
            {
                if (msg.Key == _o.PadFx1NoteBase) return new ControllerEvent.EchoHold(deck, Pressed: false);
                if (msg.Key == _o.PadFx1NoteBase + 1) return new ControllerEvent.RollHold(deck, Pressed: false);
                if (msg.Key == _o.PadFx1NoteBase + 2) return new ControllerEvent.CrushHold(deck, Pressed: false);
                if (msg.Key == _o.PadFx1NoteBase + 3) return new ControllerEvent.TransHold(deck, Pressed: false);
                return null;
            }
            int pad = msg.Key - _o.PadNoteBase;
            if ((uint)pad < PadsPerPage)
                return new ControllerEvent.HotCuePad(deck, pad, Shifted: true, Pressed: true);
            int jumpPad = msg.Key - _o.PadBeatJumpNoteBase;
            if ((uint)jumpPad < PadsPerPage && jumpPad < _o.BeatJumpPadBeats.Length)
                return new ControllerEvent.BeatJumpPad(deck, jumpPad, _o.BeatJumpPadBeats[jumpPad], Shifted: true);
            return null;
        }

        // Everything else is a press-only action — ignore the release edge so the
        // existing single-shot handlers don't fire twice per tap.
        if (!msg.IsDown) return null;

        if (msg.Channel == _o.Deck0Channel && msg.Key == _o.PlayNote)
            return new ControllerEvent.PlayPressed(Deck: 0);
        if (msg.Channel == _o.Deck1Channel && msg.Key == _o.PlayNote)
            return new ControllerEvent.PlayPressed(Deck: 1);

        // (The CUE transport button is matched above, with both edges. CueNote below is the unrelated headphone-cue toggle.)

        // Headphone CUE buttons (per deck) — toggle this deck into the
        // pre-fader headphone cue mix (output ch3-4). Master/cue blend is done
        // by the FLX-4 hardware MIXING knob, so we only track membership.
        if (msg.Channel == _o.Deck0Channel && msg.Key == _o.CueNote)
            return new ControllerEvent.CueToggle(Deck: 0);
        if (msg.Channel == _o.Deck1Channel && msg.Key == _o.CueNote)
            return new ControllerEvent.CueToggle(Deck: 1);

        // MASTER CUE — headphone monitor of master. The FLX-4 does the audio
        // blend in hardware; we route the press to the model only to light its LED.
        if (msg.Channel == _o.MasterCueChannel && msg.Key == _o.MasterCueNote)
            return new ControllerEvent.MasterCuePressed();

        // Top scroll-wheel cluster — per-deck LOAD buttons.
        if (msg.Channel == _o.LoadChannel && msg.Key == _o.LoadDeck0Note)
            return new ControllerEvent.LoadToDeck(Deck: 0);
        if (msg.Channel == _o.LoadChannel && msg.Key == _o.LoadDeck1Note)
            return new ControllerEvent.LoadToDeck(Deck: 1);

        // The press-only pads. Each page has its own note range on the same pad channel, so the pages
        // need no tracking here: BEAT JUMP pads jump by their beats, SAMPLER pads 1-3 mute and 5-7 solo
        // Vocals / Instrumental / Drums, BEAT LOOP pads toggle a loop of their beats. The KEYBOARD, PAD FX2
        // and KEY SHIFT pads have no job: they fall through to null and send nothing.
        // (HOT CUE and the PAD FX1 echo and roll pads are matched above,
        // since they need both edges.) The Controller tracks the active page only to know
        // which pad LEDs to repaint on a page switch (see Controller.SetPadPage).
        if (msg.Channel == _o.PadDeck0Channel || msg.Channel == _o.PadDeck1Channel)
        {
            int deck = msg.Channel == _o.PadDeck0Channel ? 0 : 1;

            int jumpPad = msg.Key - _o.PadBeatJumpNoteBase;
            if ((uint)jumpPad < PadsPerPage && jumpPad < _o.BeatJumpPadBeats.Length)
                return new ControllerEvent.BeatJumpPad(deck, jumpPad, _o.BeatJumpPadBeats[jumpPad], Shifted: false);

            int samplerPad = msg.Key - _o.PadSamplerNoteBase;
            if (samplerPad == _o.StemDrumsPad) return new ControllerEvent.StemToggle(deck, Group: 0);
            if (samplerPad == _o.StemVocalsPad) return new ControllerEvent.StemToggle(deck, Group: 1);
            if (samplerPad == _o.StemInstrumentalPad) return new ControllerEvent.StemToggle(deck, Group: 2);
            if (samplerPad == _o.StemSoloDrumsPad) return new ControllerEvent.StemSolo(deck, Group: 0);
            if (samplerPad == _o.StemSoloVocalsPad) return new ControllerEvent.StemSolo(deck, Group: 1);
            if (samplerPad == _o.StemSoloInstrumentalPad) return new ControllerEvent.StemSolo(deck, Group: 2);

            int loopPad = msg.Key - _o.PadBeatLoopNoteBase;
            if ((uint)loopPad < PadsPerPage && loopPad < _o.BeatLoopPadBeats.Length)
                return new ControllerEvent.BeatLoopPad(deck, loopPad, _o.BeatLoopPadBeats[loopPad]);
        }

        // The four pad-mode buttons, alone or with Shift (the firmware sends the chord as its own note) —
        // switch the controller's own pad mode (on each deck's channel). Press edge only; the Controller
        // tracks per-deck page state and LEDs.
        if (msg.Channel == _o.Deck0Channel || msg.Channel == _o.Deck1Channel)
        {
            int deck = msg.Channel == _o.Deck0Channel ? 0 : 1;
            for (int page = 0; page < PadPageCount; page++)
                if (msg.Key == PadModeNote((PadPage)page))
                    return new ControllerEvent.PadPageSelected(deck, (PadPage)page);
        }

        // Beat-loop trio: 4 BEAT / EXIT, ½×, 2×. Deck0Channel = deck 0,
        // Deck1Channel = deck 1 on the FLX-4 (confirmed via raw MIDI capture).
        if (msg.Channel == _o.Deck0Channel && msg.Key == _o.BeatLoopToggleNote)
            return new ControllerEvent.BeatLoopToggle(Deck: 0, Bars: _o.BeatLoopToggleBars);
        if (msg.Channel == _o.Deck0Channel && msg.Key == _o.BeatLoopHalveNote)
            return new ControllerEvent.BeatLoopHalve(Deck: 0);
        if (msg.Channel == _o.Deck0Channel && msg.Key == _o.BeatLoopDoubleNote)
            return new ControllerEvent.BeatLoopDouble(Deck: 0);
        if (msg.Channel == _o.Deck1Channel && msg.Key == _o.BeatLoopToggleNote)
            return new ControllerEvent.BeatLoopToggle(Deck: 1, Bars: _o.BeatLoopToggleBars);
        if (msg.Channel == _o.Deck1Channel && msg.Key == _o.BeatLoopHalveNote)
            return new ControllerEvent.BeatLoopHalve(Deck: 1);
        if (msg.Channel == _o.Deck1Channel && msg.Key == _o.BeatLoopDoubleNote)
            return new ControllerEvent.BeatLoopDouble(Deck: 1);

        // Beatgrid nudge: dedicated FLX-4 buttons (captured via MIDI dump).
        // NudgeGridBackNote = nudge back 1 beat, NudgeGridForwardNote = nudge
        // forward. Deck = -1 → the App router picks whichever deck has an
        // active loop, or deck 0 as fallback.
        if (msg.Channel == _o.NudgeGridChannel && msg.Key == _o.NudgeGridBackNote)
            return new ControllerEvent.NudgeGrid(Deck: -1, Beats: -1);
        if (msg.Channel == _o.NudgeGridChannel && msg.Key == _o.NudgeGridForwardNote)
            return new ControllerEvent.NudgeGrid(Deck: -1, Beats: +1);

        // BEAT SYNC button (plain). BeatSyncNote = no Shift; the FLX-4 firmware
        // sends a DIFFERENT note (CycleTempoRangeNote) when Shift is held,
        // captured separately below — so we don't need to track Shift state
        // for this chord, the controller does it for us.
        if (msg.Channel == _o.Deck0Channel && msg.Key == _o.BeatSyncNote)
            return new ControllerEvent.BeatSyncPressed(Deck: 0);
        if (msg.Channel == _o.Deck1Channel && msg.Key == _o.BeatSyncNote)
            return new ControllerEvent.BeatSyncPressed(Deck: 1);

        // Shift + BEAT SYNC = cycle tempo range (Rekordbox TEMPO RANGE).
        if (msg.Channel == _o.Deck0Channel && msg.Key == _o.CycleTempoRangeNote)
            return new ControllerEvent.CycleTempoRange(Deck: 0);
        if (msg.Channel == _o.Deck1Channel && msg.Key == _o.CycleTempoRangeNote)
            return new ControllerEvent.CycleTempoRange(Deck: 1);

        return null;
    }

    public ControllerEvent? Translate(CcEvent msg)
    {
        // Crossfader: 14-bit value, MSB only (LSB ignored — 128 steps is enough).
        if (msg.Channel == _o.CrossfaderChannel && msg.Control == _o.CrossfaderControl)
            return new ControllerEvent.CrossfaderMoved(msg.Value / 127.0);

        // Per-deck channel volume faders: 14-bit, MSB on Deck0Channel / Deck1Channel.
        if (msg.Control == _o.ChannelVolumeControl && (msg.Channel == _o.Deck0Channel || msg.Channel == _o.Deck1Channel))
            return new ControllerEvent.ChannelVolumeMoved(msg.Channel == _o.Deck0Channel ? 0 : 1, msg.Value / 127.0);

        // Per-deck TRIM knob: 14-bit, MSB only (128 steps). Centre = unity.
        if (msg.Control == _o.TrimControl && (msg.Channel == _o.Deck0Channel || msg.Channel == _o.Deck1Channel))
            return new ControllerEvent.TrimMoved(msg.Channel == _o.Deck0Channel ? 0 : 1, msg.Value / 127.0);

        // Per-deck tempo fader: 14-bit, MSB only (LSB ignored; 128 steps is
        // plenty for pitch fader resolution). Pioneer convention: top of the
        // fader sends MSB = 0 (slow / negative pitch), bottom sends MSB = 127
        // (fast / positive pitch). Centre detent ≈ 64.
        if (msg.Control == _o.TempoControl && (msg.Channel == _o.Deck0Channel || msg.Channel == _o.Deck1Channel))
            return new ControllerEvent.TempoMoved(msg.Channel == _o.Deck0Channel ? 0 : 1, msg.Value / 127.0);

        // Per-deck COLOR / FILTER knob (14-bit, MSB only here — LSB is
        // ignored, 128 steps is plenty for a one-knob filter sweep). Both
        // knobs live on FilterChannel (NOT the per-deck channels). Center
        // detent sends val ≈ 64 → 0.5 → bypass.
        if (msg.Channel == _o.FilterChannel && (msg.Control == _o.FilterDeck0Control || msg.Control == _o.FilterDeck1Control))
        {
            int deck = msg.Control == _o.FilterDeck0Control ? 0 : 1;
            return new ControllerEvent.FilterMoved(deck, msg.Value / 127.0);
        }

        // Per-deck EQ pots (14-bit, MSB only here). FLX-4 sends HI/MID/LOW on
        // their own controls — Deck0Channel = Deck 1, Deck1Channel = Deck 2.
        if ((msg.Channel == _o.Deck0Channel || msg.Channel == _o.Deck1Channel) &&
            (msg.Control == _o.EqHighControl || msg.Control == _o.EqMidControl || msg.Control == _o.EqLowControl))
        {
            var band = msg.Control switch
            {
                var c when c == _o.EqHighControl => EqBand.High,
                var c when c == _o.EqMidControl  => EqBand.Mid,
                _                                => EqBand.Low,
            };
            return new ControllerEvent.EqMoved(msg.Channel == _o.Deck0Channel ? 0 : 1, band, msg.Value / 127.0);
        }

        // Top scroll-wheel rotation: signed 7-bit delta.
        //   val 1..63   →  positive (forward, e.g. val 1 = +1 tick)
        //   val 65..127 →  negative (back, two's-complement)
        if (msg.Channel == _o.BrowseRotateChannel && msg.Control == _o.BrowseRotateControl)
        {
            int delta = msg.Value < 64 ? msg.Value : msg.Value - 128;
            if (delta != 0) return new ControllerEvent.BrowseRotated(delta);
        }

        // Legacy big browse rotary (mixer section).
        if (msg.Channel == _o.BrowseRotateLegacyChannel && msg.Control == _o.BrowseRotateLegacyControl)
            return new ControllerEvent.BrowseRotated(msg.Value > 64 ? 1 : -1);

        // Jog wheel rotation. JogTopPlatterControl = top platter,
        // JogSideRingControl = side ring. Centered at JogCenter. While the
        // deck's Shift is held the firmware retransmits the top platter on
        // JogTopPlatterShiftControl (captured via MIDI dump) — same delta
        // encoding; surfaced as TopPlatter, and the App's shift state picks
        // the behaviour (4× fast search).
        if (msg.Control == _o.JogTopPlatterControl || msg.Control == _o.JogSideRingControl
            || msg.Control == _o.JogTopPlatterShiftControl)
        {
            int deck = msg.Channel == _o.Deck0Channel ? 0 : msg.Channel == _o.Deck1Channel ? 1 : -1;
            if (deck >= 0)
            {
                int delta = msg.Value - _o.JogCenter;
                if (delta != 0)
                {
                    var source = msg.Control == _o.JogSideRingControl ? JogSource.SideRing : JogSource.TopPlatter;
                    return new ControllerEvent.JogRotated(deck, delta, source);
                }
            }
        }

        return null;
    }

    /// <summary>Startup MIDI sequence that puts the FLX-4 pads into Hot Cue
    /// mode on both decks. Captured from the controller itself: pressing the
    /// HOT CUE button emits NoteOn/NoteOff on ch 1 (deck 1) or ch 2 (deck 2),
    /// note 0x1B. Sending the same bytes back asks the controller to enter
    /// that mode. Without this, Rekordbox may have left the pads in a
    /// layout we don't have mapped.
    /// Wire channel = displayed channel - 1, so:
    ///   Deck 1 displayed ch 1 → wire 0 → NoteOn status byte 0x90
    ///   Deck 2 displayed ch 2 → wire 1 → NoteOn status byte 0x91
    /// </summary>
    public byte[]? StartupInit() =>
        // NoteOn vel 0x7F then NoteOff (vel 0x00) for both decks.
        [
            0x90, 0x1B, 0x7F, 0x90, 0x1B, 0x00,  // Deck 1 HOT CUE press+release
            0x91, 0x1B, 0x7F, 0x91, 0x1B, 0x00,  // Deck 2 HOT CUE press+release
        ];

    /// <summary>The press simulation for a pad-mode button, as in <see cref="StartupInit"/>: NoteOn
    /// vel 0x7F then NoteOff on the deck's status byte, for the page's mode button (HOT CUE 0x1B, PAD FX1
    /// 0x1E, BEAT JUMP 0x20 and SAMPLER 0x22, and the Shift chords KEYBOARD 0x69, PAD FX2 0x6B, BEAT LOOP
    /// 0x6D and KEY SHIFT 0x6F; all but the first two match Mixxx's DDJ-FLX4 values and are not yet
    /// captured on this unit).</summary>
    public byte[]? RenderPadMode(int deck, PadPage page)
    {
        if (deck is not (0 or 1)) return null;
        int note = PadModeNote(page);
        if (note < 0) return null;
        byte status = (byte)(0x90 + deck);
        return [status, (byte)note, 0x7F, status, (byte)note, 0x00];
    }

    /// <summary>The note of a page's pad-mode button, or -1 for no such page.</summary>
    private int PadModeNote(PadPage page) => page switch
    {
        PadPage.HotCue => _o.PadModeHotCueNote,
        PadPage.PadFx1 => _o.PadModePadFx1Note,
        PadPage.BeatJump => _o.PadModeBeatJumpNote,
        PadPage.Sampler => _o.PadModeSamplerNote,
        PadPage.Keyboard => _o.PadModeKeyboardNote,
        PadPage.PadFx2 => _o.PadModePadFx2Note,
        PadPage.BeatLoop => _o.PadModeBeatLoopNote,
        PadPage.KeyShift => _o.PadModeKeyShiftNote,
        _ => -1,
    };

    /// <summary>The note of pad 0 of a page. Only called for a page <see cref="PadModeNote"/> knows.</summary>
    private int PadNoteBaseOf(PadPage page) => page switch
    {
        PadPage.HotCue => _o.PadNoteBase,
        PadPage.PadFx1 => _o.PadFx1NoteBase,
        PadPage.BeatJump => _o.PadBeatJumpNoteBase,
        PadPage.Sampler => _o.PadSamplerNoteBase,
        PadPage.Keyboard => _o.PadKeyboardNoteBase,
        PadPage.PadFx2 => _o.PadFx2NoteBase,
        PadPage.BeatLoop => _o.PadBeatLoopNoteBase,
        _ => _o.PadKeyShiftNoteBase,
    };

    /// <summary>A pad LED: the pad's note echoed on its own NoteOn status byte (deck 1 pad channel 8 → 0x97,
    /// deck 2 pad channel 10 → 0x99), velocity <see cref="DdjFlx4Options.PadLightOnVelocity"/> when lit and
    /// <see cref="DdjFlx4Options.PadLightOffVelocity"/> when dark; the pads are single-colour. Matches Mixxx's
    /// DDJ-FLX4 values; not yet captured on this unit.</summary>
    public byte[]? RenderPadLight(int deck, PadPage page, int pad, PadLight light)
    {
        if (deck is not (0 or 1) || (uint)pad >= PadsPerPage || PadModeNote(page) < 0) return null;
        int channel = deck == 0 ? _o.PadDeck0Channel : _o.PadDeck1Channel;
        return [(byte)(_o.DeckLightStatusBase + channel - 1), (byte)(PadNoteBaseOf(page) + pad),
            light == PadLight.On ? _o.PadLightOnVelocity : _o.PadLightOffVelocity];
    }

    /// <summary>The meter bytes for a linear peak: CC <see cref="DdjFlx4Options.MeterControl"/> on the deck's channel
    /// (status 0xB0 + deck). dB → value in three segments: silent below the floor, then up through green to its top at
    /// the orange start, up through orange to the red start, then red; full scale or more is the top value.
    /// Per Pioneer's MIDI list; the scale is not yet checked against the lit LEDs on this unit.</summary>
    public byte[]? RenderLevelMeter(int deck, double level)
    {
        if (deck is not (0 or 1)) return null;
        double db = level <= 0 ? double.NegativeInfinity : 20.0 * Math.Log10(level);
        double value;
        if (db <= _o.MeterFloorDb) value = 0;
        else if (db < _o.MeterOrangeDb) value = Lerp(0, _o.MeterGreenTop, (db - _o.MeterFloorDb) / (_o.MeterOrangeDb - _o.MeterFloorDb));
        else if (db < _o.MeterRedDb) value = Lerp(_o.MeterGreenTop + 1, _o.MeterOrangeTop, (db - _o.MeterOrangeDb) / (_o.MeterRedDb - _o.MeterOrangeDb));
        else value = Lerp(_o.MeterOrangeTop + 1, _o.MeterRedTop, Math.Min(1.0, db / -_o.MeterRedDb + 1.0));
        return [(byte)(0xB0 + deck), (byte)_o.MeterControl, (byte)Math.Clamp((int)Math.Round(value), 0, 127)];
    }

    private double Lerp(double from, double to, double t) => from + (to - from) * t;

    // --- Output / LEDs ---------------------------------------------------------
    // The FLX-4 lights a button by echoing its note back with velocity
    // ButtonLightOnVelocity (on) / ButtonLightOffVelocity (off): deck CUE on
    // the deck's channel (status DeckLightStatusBase + deck, note CueLightNote);
    // MASTER CUE on MasterCueLightStatus/-Note. Notes match the buttons' input
    // notes captured via MIDI dump.
    public byte[]? RenderLight(ControllerLight light, bool on)
    {
        byte vel = on ? _o.ButtonLightOnVelocity : _o.ButtonLightOffVelocity;
        return light.Function switch
        {
            LightFunction.Cue when light.Deck is 0 or 1
                => [(byte)(_o.DeckLightStatusBase + light.Deck), (byte)_o.CueLightNote, vel],
            LightFunction.TransportCue when light.Deck is 0 or 1
                => [(byte)(_o.DeckLightStatusBase + light.Deck), (byte)_o.TransportCueLightNote, vel],
            LightFunction.MasterCue
                => [(byte)_o.MasterCueLightStatus, (byte)_o.MasterCueLightNote, vel],
            LightFunction.BeatSync when light.Deck is 0 or 1
                => [(byte)(_o.DeckLightStatusBase + light.Deck), (byte)_o.BeatSyncLightNote, vel],
            // PLAY / PAUSE, loop IN and loop OUT LEDs: the button's own note on the deck's status byte, as the Cue light.
            // Per Pioneer's MIDI list; not yet captured on this unit.
            LightFunction.Play when light.Deck is 0 or 1
                => [(byte)(_o.DeckLightStatusBase + light.Deck), (byte)_o.PlayLightNote, vel],
            LightFunction.LoopIn when light.Deck is 0 or 1
                => [(byte)(_o.DeckLightStatusBase + light.Deck), (byte)_o.LoopInLightNote, vel],
            LightFunction.LoopOut when light.Deck is 0 or 1
                => [(byte)(_o.DeckLightStatusBase + light.Deck), (byte)_o.LoopOutLightNote, vel],
            // Track-loaded light: status 9F, the deck's index as the note.
            LightFunction.TrackLoaded when light.Deck is 0 or 1
                => [(byte)_o.TrackLoadedLightStatus, (byte)light.Deck, vel],
            // Pad-mode button LEDs: the mode note echoed back on the deck's own
            // status byte, as Cue/BeatSync. Matches Mixxx's DDJ-FLX4 values; not
            // yet captured on this unit.
            LightFunction.PadMode when light.Deck is 0 or 1 && PadModeNote((PadPage)light.Index) >= 0
                => [(byte)(_o.DeckLightStatusBase + light.Deck), (byte)PadModeNote((PadPage)light.Index), vel],
            _ => null,
        };
    }
}
