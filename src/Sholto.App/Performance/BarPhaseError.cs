namespace Sholto.App.Performance;

/// <summary>See <see cref="IBarPhaseError"/>.</summary>
public sealed class BarPhaseError : IBarPhaseError
{
    private const double MsPerMinute = 60000.0;

    public double Beats(in BeatPosition moving, in BeatPosition other)
    {
        double diffBars = WrapHalf(BarPhase(other) - BarPhase(moving));
        return diffBars * moving.BeatsPerBar;
    }

    public double Ms(in BeatPosition moving, in BeatPosition other, double bpm) => Beats(moving, other) * MsPerMinute / bpm;

    private double BarPhase(in BeatPosition p) => (p.BeatInBar - 1 + p.BeatFraction) / Math.Max(p.BeatsPerBar, 1);

    /// <summary>Wrap into [-0.5, 0.5).</summary>
    private double WrapHalf(double x) => x - Math.Floor(x + 0.5);
}
