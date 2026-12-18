namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>Beat and downbeat detection for a decoded track: an in-process analyser (it needs the samples, not
/// a file path). Required: a track without beats has no grid, so a failure here is surfaced by the caller.</summary>
public interface IBeatAnalyzer : IAnalyzer
{
    /// <summary>Raw beat and downbeat detections, before grid fitting. Throws when the model is missing or the run fails.</summary>
    Task<DetectedBeats> AnalyzeAsync(DecodedTrack track, CancellationToken ct = default);
}
