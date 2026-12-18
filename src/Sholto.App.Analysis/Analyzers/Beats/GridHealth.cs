namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>How the final beat grid compares with the tracker's raw beats, measured once per analysis.
/// Residual = a raw beat minus the nearest grid line.</summary>
/// <param name="InlierFraction">Share of the raw beats within the inlier tolerance of a grid line.</param>
/// <param name="ResidualRmsMs">Root-mean-square residual of the inliers, in milliseconds.</param>
/// <param name="SlopeMsPerMin">Least-squares slope of the inlier residual against time, in ms per minute.
/// Non-zero means the grid tempo is wrong.</param>
/// <param name="WorstSegmentStartSec">Start of the stretch (default 16 bars) whose median residual is largest.</param>
/// <param name="WorstSegmentMedianMs">That stretch's median residual, in milliseconds (signed).</param>
/// <param name="Verdict">The one-word summary, thresholds in <see cref="GridHealthOptions"/>.</param>
public sealed record GridHealth(
    double InlierFraction,
    double ResidualRmsMs,
    double SlopeMsPerMin,
    double WorstSegmentStartSec,
    double WorstSegmentMedianMs,
    GridVerdict Verdict)
{
    /// <summary>One log line, for example <c>grid: 175.00 BPM, 96% on grid, 7 ms RMS, 0.0 ms/min, Good</c>.</summary>
    public string Describe(double bpm) =>
        FormattableString.Invariant(
            $"grid: {bpm:F2} BPM, {InlierFraction * 100:F0}% on grid, {ResidualRmsMs:F0} ms RMS, {SlopeMsPerMin:F1} ms/min, {Verdict}");
}
