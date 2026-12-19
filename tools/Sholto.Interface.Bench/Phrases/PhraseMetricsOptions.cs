namespace Sholto.Interface.Bench.Phrases;

/// <summary>The yardsticks of the `phrases` command: how close a detected boundary must be to count as a hit, and what
/// counts as a boundary far from its change.</summary>
public sealed record PhraseMetricsOptions
{
    /// <summary>A detected boundary within this many seconds of a label is a tight hit.</summary>
    public double TightToleranceSec { get; init; } = 0.5;

    /// <summary>A detected boundary within this many seconds of a label is a loose hit; farther ones are unmatched.</summary>
    public double LooseToleranceSec { get; init; } = 3.0;

    /// <summary>A visible boundary whose phrase line is at least this many bars from the change it came from is a warning.</summary>
    public int WarnBars { get; init; } = 3;

    /// <summary>The signed bar-error histogram runs from minus to plus this many bars; larger errors go to one overflow count.</summary>
    public int HistogramBars { get; init; } = 8;

    /// <summary>The phrase length the phase-error histogram is taken modulo.</summary>
    public int PhraseBars { get; init; } = 8;
}
