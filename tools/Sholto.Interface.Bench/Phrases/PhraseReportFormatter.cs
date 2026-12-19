using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;

namespace Sholto.Interface.Bench.Phrases;

/// <inheritdoc cref="IPhraseReportFormatter"/>
public sealed class PhraseReportFormatter(IOptions<PhraseMetricsOptions> options) : IPhraseReportFormatter
{
    private readonly PhraseMetricsOptions _options = options.Value;

    public string FormatTrack(PhraseTrackResult track)
    {
        var text = new StringBuilder();
        text.AppendLine(Inv($"== {track.Title}  ({track.LabelSecs.Count} labels, {track.Boundaries.Count} detected)"));
        text.AppendLine("   label s  label bar  nearest bar  error  snap  novelty");
        foreach (var row in track.Rows)
            text.AppendLine(Inv($"  {row.LabelSec,8:F2}  {row.LabelBar,9}  {Or(row.DetectedBar),11}  {Or(row.BarError, "+0;-0;0"),5}  {Or(row.SnapDistance, "+0;-0;0"),4}  {Or(row.Novelty),7}"));
        if (track.Unmatched.Count == 0)
            text.AppendLine(Inv($"  unmatched detections: none (within {_options.LooseToleranceSec:0.#} s of a label)"));
        else
        {
            text.AppendLine(Inv($"  unmatched detections (no label within {_options.LooseToleranceSec:0.#} s):"));
            foreach (var b in track.Unmatched)
                text.AppendLine(Inv($"    bar {b.Bar}  {b.Sec:F2} s  snap {Or(b.SnapDistance, "+0;-0;0")}  novelty {Or(b.Novelty)}"));
        }
        return text.ToString();
    }

    public string FormatMetrics(PhraseMetrics m)
    {
        var text = new StringBuilder();
        text.AppendLine(Inv($"== Metrics over {m.Tracks} tracks, {m.Labels} labels, {m.Detections} detected boundaries"));
        text.AppendLine(Inv($"hit rate +/-{_options.TightToleranceSec:0.#} s : {Rate(m.Tight)}"));
        text.AppendLine(Inv($"hit rate +/-{_options.LooseToleranceSec:0.#} s : {Rate(m.Loose)}"));
        text.AppendLine(Inv($"exact bar     : {m.ExactBars}/{m.Labels} = {m.ExactRate:P1}"));
        text.AppendLine(Inv($"within 1 bar  : {m.WithinOneBar}/{m.Labels} = {m.WithinOneRate:P1}"));
        text.AppendLine(Inv($"no detection  : {m.NoDetection} labels on tracks with no boundary"));
        text.AppendLine("signed bar error (detected - label; + = app late):");
        int width = _options.HistogramBars;
        for (int i = 0; i < m.BarErrorHistogram.Count; i++)
            text.AppendLine(Inv($"  {i - width,3:+0;-0;0} {m.BarErrorHistogram[i],4} {Bar(m.BarErrorHistogram[i])}"));
        text.AppendLine(Inv($"  beyond +/-{width}: {m.BarErrorOutOfRange}"));
        text.AppendLine(Inv($"phase error mod {_options.PhraseBars} bars (0 = on the phrase):"));
        for (int i = 0; i < m.PhaseErrorHistogram.Count; i++)
            text.AppendLine(Inv($"  {i,3} {m.PhaseErrorHistogram[i],4} {Bar(m.PhaseErrorHistogram[i])}"));
        text.AppendLine(Inv($"warning metric: {m.WarningBoundaries}/{m.VisibleBoundaries} visible boundaries are {_options.WarnBars}+ bars from their change = {m.WarningShare:P1}"));
        return text.ToString();
    }

    private string Rate(PhraseHitRate r) =>
        Inv($"P {r.Precision:P1}  R {r.Recall:P1}  F {r.F:P1}  ({r.Matched} matched of {r.Labels} labels, {r.Detections} detected)");

    private string Bar(int count) => new('#', count);

    private string Or(int? value, string format = "0") => value is { } v ? v.ToString(format, CultureInfo.InvariantCulture) : "-";

    private string Or(float? value) => value is { } v ? v.ToString("F2", CultureInfo.InvariantCulture) : "-";

    private string Inv(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
