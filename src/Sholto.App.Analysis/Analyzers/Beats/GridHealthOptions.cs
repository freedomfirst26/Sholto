namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>Thresholds of the grid health measurement (<see cref="GridHealthFactory"/>), supplied via the
/// standard <c>IOptions&lt;GridHealthOptions&gt;</c> pipeline.</summary>
public sealed class GridHealthOptions
{
    /// <summary>A raw beat is on the grid when it is within this many seconds of a grid line.</summary>
    public double InlierToleranceSec { get; set; } = 0.04;

    /// <summary>At least this share of the beats on the grid for a Good verdict.</summary>
    public double GoodInlierFraction { get; set; } = 0.8;

    /// <summary>Under this share on the grid the verdict is Poor.</summary>
    public double PoorInlierFraction { get; set; } = 0.5;

    /// <summary>A residual slope steeper than this (ms per minute, either way) is Drifting.</summary>
    public double MaxSlopeMsPerMin { get; set; } = 5;

    /// <summary>A stretch whose median residual is further than this (ms) from the grid makes the track Wandering.</summary>
    public double MaxWorstSegmentMs { get; set; } = 20;

    /// <summary>Length of the stretch the worst-segment check looks at, in bars.</summary>
    public int SegmentBars { get; set; } = 16;

    /// <summary>How far the stretch moves along between checks, in bars.</summary>
    public int SegmentStepBars { get; set; } = 4;

    /// <summary>A stretch needs at least this many beats in it to count.</summary>
    public int MinSegmentBeats { get; set; } = 16;
}
