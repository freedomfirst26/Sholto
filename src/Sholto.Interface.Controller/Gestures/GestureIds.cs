namespace Sholto.Interface.Controller.Gestures;

/// <summary>Every gesture the recognizer can emit. These ids are the join between
/// the code that resolves a gesture and the data file that describes it, so treat
/// them as a published contract: renaming one breaks the Faceplate data file, and
/// the Faceplate's coverage test will say so.</summary>
internal static class GestureIds
{
    // Transport
    public const string PlayPress            = "play.press";
    public const string CueTransportPlain    = "cue.transport.press";
    public const string CueTransportRestart  = "cue.transport.shift";
    public const string CueHeadphoneToggle   = "cue.headphone.press";
    public const string MasterCueToggle      = "mastercue.press";
    public const string SyncPress            = "sync.press";
    public const string SyncCycleTempoRange  = "sync.shift";
    public const string LoadPress            = "load.press";

    // Jog
    public const string JogTopTurn           = "jog.top.turn";
    public const string JogTopShiftTurn      = "jog.top.shift.turn";
    public const string JogTopTouch          = "jog.top.touch";
    public const string JogRingTurn          = "jog.ring.turn";

    // Mixer
    public const string EqTurn               = "eq.turn";
    public const string EqStemLevelTurn      = "eq.stemlevel.turn";
    public const string FilterTurn           = "filter.turn";
    public const string TrimTurn             = "trim.turn";
    public const string VolumeMove           = "volume.move";
    public const string TempoMove            = "tempo.move";
    public const string CrossfaderMove       = "crossfader.move";

    // Pads
    public const string PadHotCuePress       = "pad.hotcue.press";
    public const string PadHotCueDelete      = "pad.hotcue.delete";
    public const string PadEcho              = "pad.padfx1.echo";
    public const string PadRoll              = "pad.padfx1.roll";
    public const string PadCrush             = "pad.padfx1.crush";
    public const string PadTrans             = "pad.padfx1.trans";
    public const string PadBeatJump          = "pad.beatjump.press";
    public const string PadBeatJumpHalve     = "pad.beatjump.halve";
    public const string PadBeatJumpDouble    = "pad.beatjump.double";
    public const string PadStemDrums         = "pad.sampler.drums";
    public const string PadStemVocals        = "pad.sampler.vocals";
    public const string PadStemInstrumental  = "pad.sampler.instrumental";
    public const string PadStemSoloDrums     = "pad.sampler.solo.drums";
    public const string PadStemSoloVocals    = "pad.sampler.solo.vocals";
    public const string PadStemSoloInstrumental = "pad.sampler.solo.instrumental";
    public const string PadModeHotCue        = "padmode.hotcue.press";
    public const string PadModePadFx1        = "padmode.padfx1.press";
    public const string PadModeBeatJump      = "padmode.beatjump.press";
    public const string PadModeSampler       = "padmode.sampler.press";

    // Loops and grid
    public const string BeatLoopToggle       = "beatloop.toggle";
    public const string BeatLoopHalve        = "beatloop.halve";
    public const string BeatLoopDouble       = "beatloop.double";
    public const string GridNudgeBack        = "gridnudge.back";
    public const string GridNudgeForward     = "gridnudge.forward";
    public const string BeatFxShorter        = "beatfx.shorter";
    public const string BeatFxLonger         = "beatfx.longer";

    // Browse
    public const string BrowseTurn           = "browse.turn";
    public const string BrowsePressShort     = "browse.press.short";
    public const string BrowsePressHold      = "browse.press.hold";

    // Modifiers — emitted so the Faceplate can show them being held.
    public const string ShiftHold            = "shift.hold";
}
