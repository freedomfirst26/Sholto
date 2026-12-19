namespace Sholto.Interface.Bench.Phrases;

/// <summary>Turns results into the text the command prints.</summary>
public interface IPhraseReportFormatter
{
    /// <summary>One track: a row per label and the detections with no label near them.</summary>
    string FormatTrack(PhraseTrackResult track);

    /// <summary>The summary: hit rates, exact and one-bar rates, the two histograms and the warning share.</summary>
    string FormatMetrics(PhraseMetrics metrics);
}
