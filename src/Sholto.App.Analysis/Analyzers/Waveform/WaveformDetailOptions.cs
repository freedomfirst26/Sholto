namespace Sholto.App.Analysis.Analyzers.Waveform;

/// <summary>How the fine (detail) waveform is measured, supplied via the standard
/// <c>IOptions&lt;WaveformDetailOptions&gt;</c> pipeline. Defaults live here.</summary>
public sealed class WaveformDetailOptions
{
    /// <summary>Samples per detail column: 320 at 48 kHz is 150 columns a second, Rekordbox's rate.</summary>
    public int SamplesPerColumn { get; set; } = 320;

    /// <summary>Release time of the low band's envelope follower, in ms. The attack is instant, so a kick's
    /// front stays on the transient; the release only removes the cycle ripple.</summary>
    public float LowReleaseMs { get; set; } = 25f;

    /// <summary>Release time of the mid band's envelope follower, in ms.</summary>
    public float MidReleaseMs { get; set; } = 12f;

    /// <summary>Release time of the high band's envelope follower, in ms.</summary>
    public float HighReleaseMs { get; set; } = 6f;
}
