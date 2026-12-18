namespace Sholto.App.Decks;

/// <summary>How the transport CUE button's cue point is set and shown, supplied via the standard
/// <c>IOptions&lt;CuePointOptions&gt;</c> pipeline.</summary>
public sealed class CuePointOptions
{
    /// <summary>Snap a new cue point to the nearest analysed beat (Rekordbox's quantize); off keeps the raw playhead.</summary>
    public bool SnapToBeat { get; set; } = true;

    /// <summary>How close the playhead must be to the cue point, in seconds, to count as "at the cue point".</summary>
    public double AtCueToleranceSec { get; set; } = 0.03;

    /// <summary>Half of the CUE light's blink period while paused away from the cue point, in milliseconds.</summary>
    public double BlinkHalfPeriodMs { get; set; } = 300;
}
