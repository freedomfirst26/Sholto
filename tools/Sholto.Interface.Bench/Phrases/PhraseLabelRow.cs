namespace Sholto.Interface.Bench.Phrases;

/// <summary>One hand label set against the nearest detected boundary.</summary>
/// <param name="LabelSec">The marker position in seconds.</param>
/// <param name="LabelBar">The marker rounded to the nearest downbeat, as a bar index.</param>
/// <param name="DetectedBar">The detected boundary nearest in bars (the earlier on a tie), or null if none was detected.</param>
/// <param name="BarError">Detected minus label in bars: positive means the app is late. Null with no detection.</param>
/// <param name="SnapDistance">How far snapping moved the detected boundary from its change point, or null.</param>
/// <param name="Novelty">The novelty of that boundary's change point, or null.</param>
public readonly record struct PhraseLabelRow(
    double LabelSec, int LabelBar, int? DetectedBar, int? BarError, int? SnapDistance, float? Novelty);
