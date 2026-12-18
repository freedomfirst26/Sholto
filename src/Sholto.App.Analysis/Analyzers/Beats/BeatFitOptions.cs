namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>Tunables of <see cref="BeatTempoFitter"/>, supplied via the standard
/// <c>IOptions&lt;BeatFitOptions&gt;</c> pipeline.</summary>
public sealed class BeatFitOptions
{
    /// <summary>Fewer detected beats than this and there is no fit (so no grid and a BPM of 0).</summary>
    public int MinBeats { get; set; } = 8;

    /// <summary>Beats per seed window: a window holds this many beat gaps (so one more beat).</summary>
    public int WindowBeats { get; set; } = 32;

    /// <summary>How many beats the seed window moves along between windows.</summary>
    public int WindowStep { get; set; } = 16;

    /// <summary>A window is "clean" (steady tempo, no fill or break) when the standard deviation of its beat gaps is under this.</summary>
    public double CleanWindowGapSdSec { get; set; } = 0.015;

    /// <summary>The phase-coherence search covers the seed tempo plus and minus this fraction (0.02 = 2%).</summary>
    public double SearchSpan { get; set; } = 0.02;

    /// <summary>BPM step of the phase-coherence search.</summary>
    public double SearchStepBpm { get; set; } = 0.002;

    /// <summary>A beat is on the grid when it is within this many seconds of the nearest grid line.</summary>
    public double InlierToleranceSec { get; set; } = 0.04;

    /// <summary>How many times the line is refitted through the beats that sit on it.</summary>
    public int Refits { get; set; } = 3;
}
