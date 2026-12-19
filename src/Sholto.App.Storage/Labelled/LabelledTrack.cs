using Sholto.App.Analysis.Analyzers;

namespace Sholto.App.Storage.Labelled;

/// <summary>One track of a crate as stored, with what is needed to rebuild the grid it was labelled on.</summary>
/// <param name="Path">The audio file path.</param>
/// <param name="Title">Track title.</param>
/// <param name="DurationSec">Track length in seconds, 0 when unknown.</param>
/// <param name="Analysis">The cached basic analysis, or null when none is stored or its format is no longer readable.</param>
/// <param name="BpmOverride">The saved hand-tuned BPM, or null for the detected one.</param>
/// <param name="OffsetSec">The saved grid shift in seconds (0 when never nudged).</param>
/// <param name="AdjustmentGridVersion">The grid version the saved correction was made against; null when no correction is saved.</param>
/// <param name="MarkerSecs">Positions of the track's Memory markers in seconds, earliest first.</param>
public sealed record LabelledTrack(
    string Path,
    string Title,
    double DurationSec,
    BasicAnalysis? Analysis,
    double? BpmOverride,
    double OffsetSec,
    int? AdjustmentGridVersion,
    IReadOnlyList<double> MarkerSecs);
