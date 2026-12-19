using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.Interface.Bench.Phrases;

/// <inheritdoc cref="IPhraseTrackResultFactory"/>
public sealed class PhraseTrackResultFactory(IPhraseBoundaryMatcher matcher, IOptions<PhraseMetricsOptions> options) : IPhraseTrackResultFactory
{
    private readonly IPhraseBoundaryMatcher _matcher = matcher;
    private readonly PhraseMetricsOptions _options = options.Value;

    public PhraseTrackResult Create(
        string title, Beatgrid grid, IReadOnlyList<double> labelSecs, IReadOnlyList<SongSection> sections, PhraseSectionTrace? trace)
    {
        var boundaries = new List<PhraseBoundary>();
        for (int i = 1; i < sections.Count; i++)
            boundaries.Add(BoundaryAt(grid, sections[i].StartBar, trace));

        var rows = labelSecs.Select(sec => RowFor(grid, sec, boundaries)).ToList();

        var matching = _matcher.Match(labelSecs, boundaries.Select(b => b.Sec).ToList(), _options.LooseToleranceSec);
        var unmatched = boundaries.Where((_, i) => !matching.DetectedMatched[i]).ToList();
        return new PhraseTrackResult(title, labelSecs, rows, boundaries, unmatched);
    }

    private PhraseBoundary BoundaryAt(Beatgrid grid, int bar, PhraseSectionTrace? trace)
    {
        // Several change points can snap to one line; the strongest is the one the boundary stands for.
        var change = trace?.Changes.Where(c => c.SnappedBar == bar).OrderByDescending(c => c.Strength).Select(c => (PhraseChangePoint?)c).FirstOrDefault();
        return change is { } c
            ? new PhraseBoundary(bar, grid.DownbeatAt(bar), c.Bar, bar - c.Bar, c.Strength)
            : new PhraseBoundary(bar, grid.DownbeatAt(bar), null, null, null);
    }

    private PhraseLabelRow RowFor(Beatgrid grid, double labelSec, List<PhraseBoundary> boundaries)
    {
        int labelBar = (int)Math.Round((labelSec - grid.FirstDownbeatSec) / grid.BarPeriodSec);
        PhraseBoundary? nearest = null;
        foreach (var b in boundaries)
            if (nearest is null || Math.Abs(b.Bar - labelBar) < Math.Abs(nearest.Value.Bar - labelBar)) nearest = b;
        return nearest is { } n
            ? new PhraseLabelRow(labelSec, labelBar, n.Bar, n.Bar - labelBar, n.SnapDistance, n.Novelty)
            : new PhraseLabelRow(labelSec, labelBar, null, null, null, null);
    }
}
