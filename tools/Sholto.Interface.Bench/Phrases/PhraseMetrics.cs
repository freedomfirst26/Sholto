namespace Sholto.Interface.Bench.Phrases;

/// <summary>The summary over every labelled track.</summary>
/// <param name="Tracks">Tracks measured.</param>
/// <param name="Labels">Labels across them.</param>
/// <param name="Detections">Visible boundaries across them.</param>
/// <param name="Tight">Hit rate within the tight tolerance (0.5 s).</param>
/// <param name="Loose">Hit rate within the loose tolerance (3 s).</param>
/// <param name="ExactBars">Labels whose nearest detected boundary is on the same bar.</param>
/// <param name="WithinOneBar">Labels whose nearest detected boundary is within one bar.</param>
/// <param name="NoDetection">Labels on tracks where no boundary was detected.</param>
/// <param name="BarErrorHistogram">Counts of signed bar error from minus to plus the histogram width, in order.</param>
/// <param name="BarErrorOutOfRange">Labels whose bar error is beyond the histogram.</param>
/// <param name="PhaseErrorHistogram">Counts of bar error modulo the phrase length, index 0 up.</param>
/// <param name="VisibleBoundaries">Boundaries that came from a change point.</param>
/// <param name="WarningBoundaries">Of those, boundaries at least the warning distance from their change point.</param>
public sealed record PhraseMetrics(
    int Tracks,
    int Labels,
    int Detections,
    PhraseHitRate Tight,
    PhraseHitRate Loose,
    int ExactBars,
    int WithinOneBar,
    int NoDetection,
    IReadOnlyList<int> BarErrorHistogram,
    int BarErrorOutOfRange,
    IReadOnlyList<int> PhaseErrorHistogram,
    int VisibleBoundaries,
    int WarningBoundaries)
{
    /// <summary>Share of labels on the same bar as a detected boundary (0 with no labels).</summary>
    public double ExactRate => Labels == 0 ? 0 : (double)ExactBars / Labels;

    /// <summary>Share of labels within one bar of a detected boundary (0 with no labels).</summary>
    public double WithinOneRate => Labels == 0 ? 0 : (double)WithinOneBar / Labels;

    /// <summary>Share of visible boundaries far from their change point; needs no labels (0 with none).</summary>
    public double WarningShare => VisibleBoundaries == 0 ? 0 : (double)WarningBoundaries / VisibleBoundaries;
}
