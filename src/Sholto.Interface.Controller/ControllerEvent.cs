using Sholto.Data;

namespace Sholto.Interface.Controller;

public abstract record ControllerEvent
{
    public record BrowseRotated(int Delta) : ControllerEvent;
    public record BrowsePressed : ControllerEvent;
    /// <summary>Browse / song-select button released. Paired with <see cref="BrowsePressed"/>
    /// so callers can implement long-press behaviour (e.g. hold to re-analyze).</summary>
    public record BrowseReleased : ControllerEvent;
    public record PlayPressed(int Deck) : ControllerEvent;
    /// <summary>The "LOAD" button for a specific deck (0=Deck 1, 1=Deck 2).</summary>
    public record LoadToDeck(int Deck) : ControllerEvent;
    /// <summary>Headphone-CUE press from the wire. The App owns the cue state and flips it.</summary>
    public record CueToggle(int Deck) : ControllerEvent;
    /// <summary>MASTER-CUE press from the wire. The App owns the cue state and flips it.</summary>
    public record MasterCuePressed : ControllerEvent;
    /// <summary>Crossfader moved. Position is normalized 0..1 (0 = full Deck 1, 1 = full Deck 2).</summary>
    public record CrossfaderMoved(double Position) : ControllerEvent;
    /// <summary>A per-deck channel fader moved. Value 0..1.</summary>
    public record ChannelVolumeMoved(int Deck, double Value) : ControllerEvent;
    /// <summary>A per-deck TRIM knob moved. Value 0..1, 0.5 = centre (unity).</summary>
    public record TrimMoved(int Deck, double Value) : ControllerEvent;
    /// <summary>Jog wheel rotation. Delta is +/- ticks (1 tick = one click of the wheel).</summary>
    public record JogRotated(int Deck, int Delta, JogSource Source) : ControllerEvent;

    /// <summary>Top-platter touch sensor (ch=1/2 0x36), both edges. Touching =
    /// true while a hand rests on the platter top. The App uses this as the
    /// authoritative scratch grab/release — a resting hand holds the deck at
    /// rate 0 instead of tripping a tick-gap timeout and snapping back to
    /// speed. Passes straight through the Controller.</summary>
    public record JogTouch(int Deck, bool Touching) : ControllerEvent;

    /// <summary>One of the three EQ pots (HI / MID / LOW). Value 0..1, 0.5 = neutral / 0 dB.</summary>
    public record EqMoved(int Deck, EqBand Band, double Value) : ControllerEvent;

    /// <summary>Per-deck COLOR / FILTER knob. Position 0..1; 0.5 = bypass,
    /// &lt; 0.5 = low-pass (further left = lower cutoff), &gt; 0.5 = high-pass
    /// (further right = higher cutoff). Center detent on FLX-4 sends val ≈ 64.</summary>
    public record FilterMoved(int Deck, double Position) : ControllerEvent;

    /// <summary>SAMPLER page pad press (pads 1-3): toggle a stem's mute.
    /// <paramref name="Group"/>: 0=Drums, 1=Vocals, 2=Instrumental (bass+other).</summary>
    public record StemToggle(int Deck, int Group) : ControllerEvent;

    /// <summary>Tempo (pitch) fader position. <paramref name="Position"/> is 0..1,
    /// 0.5 = neutral. The deck multiplies the offset by the currently selected
    /// pitch range (±6 / ±10 / ±16 / wide).</summary>
    public record TempoMoved(int Deck, double Position) : ControllerEvent;

    /// <summary>FLX-4 4 BEAT / EXIT button. Toggles an N-bar auto-loop on the
    /// deck — first press engages (snapping in to the nearest downbeat),
    /// second press exits. The Pioneer button is labelled "4 BEAT" but in
    /// practice it acts as a 4-bar loop (one musical phrase), which is the
    /// useful scale for DJing.</summary>
    public record BeatLoopToggle(int Deck, int Bars) : ControllerEvent;

    /// <summary>FLX-4 ½× button. Halves the active loop's length (loop-in stays).</summary>
    public record BeatLoopHalve(int Deck) : ControllerEvent;

    /// <summary>FLX-4 2× button. Doubles the active loop's length, clamped to track end.</summary>
    public record BeatLoopDouble(int Deck) : ControllerEvent;

    /// <summary>Nudge the beatgrid (downbeats) by ±N beats. If a loop is active
    /// on the target deck, it moves by the same offset so the listener can tune
    /// by ear. Deck = -1 means "any deck that has an active loop (or deck 0 if
    /// neither)" — the App router picks. Beats: typically ±1.</summary>
    public record NudgeGrid(int Deck, int Beats) : ControllerEvent;

    /// <summary>FLX-4 per-deck Shift modifier press / release. The FLX-4
    /// itself remaps OTHER button presses while Shift is held (e.g. Left
    /// becomes ch=5 0x4A), but those combined events don't say which
    /// deck's Shift was used. We track this state in the App layer to
    /// route combined events (like NudgeGrid) to the correct deck.</summary>
    public record DeckShift(int Deck, bool Pressed) : ControllerEvent;

    /// <summary>FLX-4 BEAT SYNC button (ch=1/2 0x58), plain press. Beat sync
    /// is not yet implemented, so this is currently a no-op.</summary>
    public record BeatSyncPressed(int Deck) : ControllerEvent;

    /// <summary>Shift + BEAT SYNC. The FLX-4 firmware remaps this chord to
    /// its own note (ch=1/2 0x60) with Shift held, so we map it directly —
    /// no need to track Shift state. Cycles the tempo-fader range
    /// (±6 → ±10 → ±16 → WIDE → ±6) like Rekordbox's TEMPO RANGE.</summary>
    public record CycleTempoRange(int Deck) : ControllerEvent;

    /// <summary>A pad-mode button press (HOT CUE, PAD FX1, BEAT JUMP or SAMPLER, or one of them with Shift
    /// for KEYBOARD, PAD FX2, BEAT LOOP or KEY SHIFT) on a deck (press edge only). The hardware has already switched its own pad mode; the App records
    /// the page and the controller lights the mode buttons from the App's event.</summary>
    public record PadPageSelected(int Deck, PadPage Page) : ControllerEvent;

    /// <summary>PAD FX1 page, pad 1 — the deck's beat-synced echo, held like
    /// roll: on while the pad is down; on release the echo stops being fed and
    /// its tail rings out (both edges matter). Pads 3-8 on this page are
    /// unmapped for now. Passes straight through the Controller to the
    /// Orchestrator.</summary>
    public record EchoHold(int Deck, bool Pressed) : ControllerEvent;

    /// <summary>PAD FX1 page, pad 2 — beat-repeat / roll, held rather than
    /// toggled: engaged while the pad is down, released the instant it comes
    /// up (both edges matter, like <see cref="EchoHold"/>). Passes
    /// straight through the Controller to the Orchestrator.</summary>
    public record RollHold(int Deck, bool Pressed) : ControllerEvent;

    /// <summary>PAD FX1 page, pad 3 — the bitcrusher, held like <see cref="RollHold"/>: engaged while the pad is
    /// down, released the instant it comes up (both edges matter). Passes straight through the Controller to the
    /// Orchestrator.</summary>
    public record CrushHold(int Deck, bool Pressed) : ControllerEvent;

    /// <summary>PAD FX1 page, pad 4 — trans (the beat gate), held like <see cref="RollHold"/>: on while the pad is down,
    /// open again the instant it comes up (both edges matter). Passes straight through the Controller to the
    /// Orchestrator.</summary>
    public record TransHold(int Deck, bool Pressed) : ControllerEvent;

    /// <summary>FLX-4 CUE transport button. The firmware sends ch=1/2 0x0C for a plain press (NoteOn) and release
    /// (NoteOff) and remaps the Shift chord to 0x48 (like Shift + BEAT SYNC), so <paramref name="Shifted"/> comes
    /// from the wire. Both edges of the plain button matter (CUE previews while held); only the press of the
    /// Shift chord is reported. Passes straight through the Controller. Plain CUE sets and uses the deck's cue point;
    /// Shift + CUE restarts the deck's track from the beginning.</summary>
    public record TransportCuePressed(int Deck, bool Shifted, bool Pressed = true) : ControllerEvent;

    /// <summary>HOT CUE page pad (<paramref name="Pad"/> 0-7), both edges. <paramref name="Shifted"/> comes from
    /// the wire: the firmware sends Shift + pad on its own note range, and sends no release for it
    /// that the mapping reports.</summary>
    public record HotCuePad(int Deck, int Pad, bool Shifted, bool Pressed) : ControllerEvent;

    /// <summary>BEAT JUMP page pad press (<paramref name="Pad"/> 0-7): move the playhead
    /// <paramref name="Beats"/> beats (negative = back). <paramref name="Shifted"/> comes from the wire, like
    /// <see cref="HotCuePad"/>'s: Shift + pad arrives on the deck's Shift pad channel.</summary>
    public record BeatJumpPad(int Deck, int Pad, double Beats, bool Shifted) : ControllerEvent;

    /// <summary>SAMPLER page solo pad press: solo stem <paramref name="Group"/> (0 = Drums, 1 = Vocals,
    /// 2 = Instrumental).</summary>
    public record StemSolo(int Deck, int Group) : ControllerEvent;

    /// <summary>BEAT LOOP page pad press (<paramref name="Pad"/> 0-7): engage a loop of
    /// <paramref name="Beats"/> beats (1/4 to 32), or exit the loop that is running.</summary>
    public record BeatLoopPad(int Deck, int Pad, double Beats) : ControllerEvent;
}
