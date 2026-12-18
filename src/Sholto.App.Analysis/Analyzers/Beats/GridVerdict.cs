namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>How well the beat grid sits on the tracker's detected beats.</summary>
public enum GridVerdict
{
    /// <summary>Most beats on the grid, no slope, no stretch where it is off.</summary>
    Good = 0,

    /// <summary>The grid's tempo is off: the residual grows or shrinks steadily along the track.</summary>
    Drifting = 1,

    /// <summary>No steady slope, but some stretch of the track, or many beats, sit away from the grid:
    /// the track's own tempo wanders, so a constant grid cannot follow it.</summary>
    Wandering = 2,

    /// <summary>Under half the beats sit on the grid: there is nothing a constant grid fits.</summary>
    Poor = 3,
}
