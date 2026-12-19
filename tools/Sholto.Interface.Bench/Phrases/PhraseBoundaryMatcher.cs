namespace Sholto.Interface.Bench.Phrases;

/// <inheritdoc cref="IPhraseBoundaryMatcher"/>
public sealed class PhraseBoundaryMatcher : IPhraseBoundaryMatcher
{
    private const double Epsilon = 1e-9;

    public PhraseMatching Match(IReadOnlyList<double> labelSecs, IReadOnlyList<double> detectedSecs, double toleranceSec)
    {
        var pairs = new List<(double Distance, int Label, int Detected)>();
        for (int l = 0; l < labelSecs.Count; l++)
            for (int d = 0; d < detectedSecs.Count; d++)
            {
                double distance = Math.Abs(detectedSecs[d] - labelSecs[l]);
                if (distance <= toleranceSec + Epsilon) pairs.Add((distance, l, d));
            }
        pairs.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance)
            : a.Label != b.Label ? a.Label.CompareTo(b.Label) : a.Detected.CompareTo(b.Detected));

        var labelUsed = new bool[labelSecs.Count];
        var detectedUsed = new bool[detectedSecs.Count];
        int matched = 0;
        foreach (var (_, label, detected) in pairs)
        {
            if (labelUsed[label] || detectedUsed[detected]) continue;
            labelUsed[label] = true;
            detectedUsed[detected] = true;
            matched++;
        }
        return new PhraseMatching(matched, detectedUsed);
    }
}
