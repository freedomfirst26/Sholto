namespace Sholto.Interface.Bench.Phrases;

/// <summary>A one-to-one pairing of labels with detected boundaries within a tolerance.</summary>
/// <param name="Matched">How many pairs.</param>
/// <param name="DetectedMatched">For each detected boundary, whether it was paired.</param>
public sealed record PhraseMatching(int Matched, IReadOnlyList<bool> DetectedMatched);
