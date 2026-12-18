namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The debug grid-fit marks one deck shows: the bars whose detected beats are off the grid.</summary>
public interface IDeckGridFitDisplay
{
    /// <summary>The marked bars (start, end in seconds); empty when the debug setting is off.</summary>
    (double Start, double End)[] Marks { get; }

    /// <summary>Raised on the UI thread when <see cref="Marks"/> has been replaced.</summary>
    event Action? Changed;

    /// <summary>Recompute the marks for the current grid. Does nothing when the debug setting is off.
    /// The work runs off the UI thread and a newer call supersedes an older one.</summary>
    void Update(double[]? rawBeats, double firstDownbeatSec, double barPeriodSec, int totalBars);
}
