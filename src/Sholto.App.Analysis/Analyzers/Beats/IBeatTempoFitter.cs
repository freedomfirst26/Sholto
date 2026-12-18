namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>The one fitter of a constant tempo and phase to a tracker's detected beat times.
/// Used for the BPM and for the grid anchor, so both come from the same line.</summary>
public interface IBeatTempoFitter
{
    /// <summary>Fits one line to the beats, numbering every beat from the line itself so extra or
    /// missing detections in fills and breaks cannot tilt it. Null when there are fewer than
    /// <see cref="BeatFitOptions.MinBeats"/> beats or fewer than 3 end up on the line.</summary>
    BeatFit? Fit(IReadOnlyList<double> beats);
}
