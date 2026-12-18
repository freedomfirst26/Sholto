namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>
/// A constant-tempo line fitted through detected beats: time = <see cref="PhaseSec"/> +
/// index * <see cref="PeriodSec"/>, where every beat's index is counted from the line itself, not
/// from its neighbours. Only the inlier beats (on the line within the tolerance) took part in the final fit.
/// </summary>
/// <param name="PeriodSec">Seconds per beat (the line's slope).</param>
/// <param name="PhaseSec">Time of beat index 0.</param>
/// <param name="InlierFraction">Fraction of the offered beats that sit on the line.</param>
/// <param name="InlierIndices">Beat index of each inlier.</param>
/// <param name="InlierTimes">Detected time of each inlier, parallel to <paramref name="InlierIndices"/>.</param>
public sealed record BeatFit(
    double PeriodSec,
    double PhaseSec,
    double InlierFraction,
    int[] InlierIndices,
    double[] InlierTimes)
{
    public double Bpm => PeriodSec > 0 ? 60.0 / PeriodSec : 0;

    /// <summary>
    /// Time of beat index 0 when the line is forced to <paramref name="periodSec"/>: the mean
    /// of (time - index * period) over the inliers. Used so the grid, whose period is the
    /// rounded BPM, is centred on the beats instead of pinned to the first one.
    /// </summary>
    public double PhaseAtPeriod(double periodSec)
    {
        double sum = 0;
        for (int j = 0; j < InlierTimes.Length; j++)
            sum += InlierTimes[j] - InlierIndices[j] * periodSec;
        return sum / InlierTimes.Length;
    }
}
