namespace Sholto.Interface.Bench.Phrases;

/// <summary>One labelled track measured against the real analyser.</summary>
/// <param name="Title">The track title.</param>
/// <param name="LabelSecs">The marker positions in seconds.</param>
/// <param name="Rows">One row per label, in label order.</param>
/// <param name="Boundaries">Every visible boundary the analyser produced.</param>
/// <param name="Unmatched">The boundaries with no label within the loose tolerance.</param>
public sealed record PhraseTrackResult(
    string Title,
    IReadOnlyList<double> LabelSecs,
    IReadOnlyList<PhraseLabelRow> Rows,
    IReadOnlyList<PhraseBoundary> Boundaries,
    IReadOnlyList<PhraseBoundary> Unmatched);
