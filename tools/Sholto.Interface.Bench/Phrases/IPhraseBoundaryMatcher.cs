namespace Sholto.Interface.Bench.Phrases;

/// <summary>Pairs hand labels with detected boundaries.</summary>
public interface IPhraseBoundaryMatcher
{
    /// <summary>Pairs each label with at most one boundary within <paramref name="toleranceSec"/> (inclusive), closest pairs first, so
    /// one boundary never counts for two labels.</summary>
    PhraseMatching Match(IReadOnlyList<double> labelSecs, IReadOnlyList<double> detectedSecs, double toleranceSec);
}
