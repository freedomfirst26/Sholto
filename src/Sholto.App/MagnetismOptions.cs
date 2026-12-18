namespace Sholto.App;

/// <summary>Tunable settings for the magnetic beat-snap, supplied via the standard
/// <c>IOptions&lt;MagnetismOptions&gt;</c> pipeline. Defaults live here; a config
/// source can override them later without touching the view model.</summary>
public sealed class MagnetismOptions
{
    /// <summary>How close the two decks' tempos must be, as a fraction (0.04 = 4%),
    /// for the magnet to engage. At/under this the beat-snap locks tempo + phase;
    /// over it the decks are treated as un-matched and the magnet stays off. 0.5%
    /// was rarely reachable by hand (~0.9 BPM at 174); 4% is easy to reach by hand
    /// and the chain icon (Eligible) and the snap both use it.</summary>
    public double BpmEligibilityTolerance { get; set; } = 0.04;

    /// <summary>The jog must have been idle this long before auto-quantize reads it as
    /// "the user let go".</summary>
    public TimeSpan JogIdleForQuantize { get; set; } = TimeSpan.FromMilliseconds(150);

    /// <summary>Auto-quantize only counts as "user released a jog gesture" if the jog was
    /// this recent. Without the window, two decks at different tempos would drift into
    /// alignment and an old jog from minutes ago would trigger a surprise seek.</summary>
    public TimeSpan JogRecencyForQuantize { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>Alignment factor (0..1, 1 = downbeats exactly together) at or over which the
    /// magnet engages: the downbeat glow shows and, once the user lets go of the jog, the snap
    /// fires. The same value drives both, so "see one, fire one".</summary>
    public double EngageThreshold { get; set; } = 0.3;

    /// <summary>Alignment factor under which the magnet re-arms after a snap. Lower than
    /// <see cref="EngageThreshold"/> on purpose: the hysteresis stops it re-firing as the
    /// factor chatters around the engage level.</summary>
    public double DisengageThreshold { get; set; } = 0.15;

    /// <summary>Downbeat misalignment, in beats, at which the alignment factor falls to 0
    /// (smoothstep from 1 at 0). Half a beat: any release snaps to the nearest beat.</summary>
    public double PhaseWindowBeats { get; set; } = 0.5;

    /// <summary>A lock is dropped when the decks' beats are further apart than this many milliseconds
    /// (checked once <see cref="LockSettle"/> has passed since the snap).</summary>
    public double LockToleranceMs { get; set; } = 20;

    /// <summary>Centre-zone snap: when the bar-phase error to the nearest downbeat (the phase meter's value) stays at or under this many ms for
    /// <see cref="CentreDwellMs"/>, the magnet snaps without a jog release. It re-arms once the error passes twice this.</summary>
    public double CentreSnapMs { get; set; } = 40;

    /// <summary>How long (ms) the error must stay inside <see cref="CentreSnapMs"/> before the centre-zone snap fires.</summary>
    public double CentreDwellMs { get; set; } = 120;

    /// <summary>Held lock: the most the follower's playback rate is nudged to keep the bar phase at 0, as a fraction (0.005 = 0.5 %, inaudible).</summary>
    public double HoldNudgeCap { get; set; } = 0.005;

    /// <summary>Held lock: rate nudge per millisecond of bar-phase error (0.002 per ms, so 2.5 ms of error reaches the cap).</summary>
    public double HoldGainPerMs { get; set; } = 0.002;

    /// <summary>Held lock: time constant, in seconds, that smooths the rate nudge so position jitter is not heard.</summary>
    public double HoldSmoothSec { get; set; } = 0.25;

    /// <summary>Held lock: a deck's playhead moving this many ms away from its playback rate between ticks counts as a seek (beat jump).</summary>
    public double SeekDetectMs { get; set; } = 120;

    /// <summary>Held lock: a bar-phase error beyond this many ms that nudging cannot fix drops the lock.</summary>
    public double HoldBreakMs { get; set; } = 100;

    /// <summary>Held lock: the follower's tempo fader moving more than this (fraction of its travel, one step of 7-bit MIDI) drops the lock.</summary>
    public double TempoUnlockDeadZone { get; set; } = 1.0 / 127;

    /// <summary>How long after a snap the offset is not judged: the seek takes a frame or two to show in the play position.</summary>
    public TimeSpan LockSettle { get; set; } = TimeSpan.FromMilliseconds(250);
}
