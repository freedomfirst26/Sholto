namespace Sholto.Interface.Controller.Model;

/// <summary>A lightable function on a controller. Logical — the per-device
/// mapping (IControllerMapping.RenderLight) turns it into actual MIDI bytes.</summary>
public enum LightFunction
{
    Cue,
    MasterCue,
    /// <summary>The PLAY / PAUSE button's light.</summary>
    Play,
    /// <summary>The BEAT SYNC button's light (on while the deck plays).</summary>
    BeatSync,
    /// <summary>The loop IN light.</summary>
    LoopIn,
    /// <summary>The loop OUT light.</summary>
    LoopOut,
    /// <summary>The deck's track-loaded light (the strip beside the jog wheel).</summary>
    TrackLoaded,
    /// <summary>The big CUE transport button next to PLAY (not the headphone <see cref="Cue"/>).</summary>
    TransportCue,
    /// <summary>A pad-mode button on a deck (HOT CUE, PAD FX1, BEAT JUMP or SAMPLER).
    /// <see cref="ControllerLight.Index"/> is the page, <c>(int)PadPage</c>.</summary>
    PadMode,
}
