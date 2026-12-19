namespace Sholto.Interface.Bench.Phrases;

/// <summary>How well detected boundaries found the labels at one tolerance.</summary>
/// <param name="Matched">Label and boundary pairs within the tolerance.</param>
/// <param name="Labels">All labels.</param>
/// <param name="Detections">All detected boundaries.</param>
public readonly record struct PhraseHitRate(int Matched, int Labels, int Detections)
{
    /// <summary>Share of detections that found a label (0 when nothing was detected).</summary>
    public double Precision => Detections == 0 ? 0 : (double)Matched / Detections;

    /// <summary>Share of labels that were found (0 when nothing was labelled).</summary>
    public double Recall => Labels == 0 ? 0 : (double)Matched / Labels;

    /// <summary>Harmonic mean of precision and recall (0 when both are 0).</summary>
    public double F => Precision + Recall == 0 ? 0 : 2 * Precision * Recall / (Precision + Recall);
}
