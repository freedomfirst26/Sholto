namespace Sholto.Interface.Bench.Phrases;

/// <summary>Adds the per-track results up into the summary metrics.</summary>
public interface IPhraseMetricsCalculator
{
    PhraseMetrics Compute(IReadOnlyList<PhraseTrackResult> tracks);
}
