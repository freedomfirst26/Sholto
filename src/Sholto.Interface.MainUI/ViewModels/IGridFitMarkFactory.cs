namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Builds the bars of a track whose detected beats sit off the effective beat grid.</summary>
public interface IGridFitMarkFactory
{
    /// <summary>One (start, end) span in seconds per marked bar. A bar is marked when the median distance of its
    /// beats from the grid is over <paramref name="thresholdSec"/>; bars with fewer than two beats are skipped.
    /// The grid has a beat every quarter of <paramref name="barPeriodSec"/>.</summary>
    (double Start, double End)[] Create(double[] rawBeats, double firstDownbeatSec, double barPeriodSec, int totalBars, double thresholdSec);
}
