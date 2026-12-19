using Microsoft.Extensions.Options;

namespace Sholto.Interface.Bench.Phrases;

/// <inheritdoc cref="IPhraseMetricsCalculator"/>
public sealed class PhraseMetricsCalculator(IPhraseBoundaryMatcher matcher, IOptions<PhraseMetricsOptions> options) : IPhraseMetricsCalculator
{
    private readonly IPhraseBoundaryMatcher _matcher = matcher;
    private readonly PhraseMetricsOptions _options = options.Value;

    public PhraseMetrics Compute(IReadOnlyList<PhraseTrackResult> tracks)
    {
        int labels = tracks.Sum(t => t.LabelSecs.Count);
        int detections = tracks.Sum(t => t.Boundaries.Count);
        int tight = tracks.Sum(t => MatchedAt(t, _options.TightToleranceSec));
        int loose = tracks.Sum(t => MatchedAt(t, _options.LooseToleranceSec));

        int width = _options.HistogramBars;
        var barHistogram = new int[2 * width + 1];
        var phaseHistogram = new int[_options.PhraseBars];
        int exact = 0, withinOne = 0, none = 0, outOfRange = 0;
        foreach (var row in tracks.SelectMany(t => t.Rows))
        {
            if (row.BarError is not { } error) { none++; continue; }
            if (error == 0) exact++;
            if (Math.Abs(error) <= 1) withinOne++;
            if (Math.Abs(error) <= width) barHistogram[error + width]++; else outOfRange++;
            phaseHistogram[((error % _options.PhraseBars) + _options.PhraseBars) % _options.PhraseBars]++;
        }

        var visible = tracks.SelectMany(t => t.Boundaries).Where(b => b.SnapDistance.HasValue).ToList();
        int warnings = visible.Count(b => Math.Abs(b.SnapDistance!.Value) >= _options.WarnBars);

        return new PhraseMetrics(
            tracks.Count, labels, detections,
            new PhraseHitRate(tight, labels, detections), new PhraseHitRate(loose, labels, detections),
            exact, withinOne, none, barHistogram, outOfRange, phaseHistogram, visible.Count, warnings);
    }

    private int MatchedAt(PhraseTrackResult track, double toleranceSec) =>
        _matcher.Match(track.LabelSecs, track.Boundaries.Select(b => b.Sec).ToList(), toleranceSec).Matched;
}
