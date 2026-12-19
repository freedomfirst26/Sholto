using Sholto.App.Decks;
using Sholto.App.Storage.Labelled;

namespace Sholto.Interface.Bench.Phrases;

/// <inheritdoc cref="IPhrasesCommand"/>
public sealed class PhrasesCommand(
    ILabelledTrackReader reader,
    IAdjustedAnalysisFactory adjusted,
    ISectionLayoutFactory layouts,
    PhraseTraceRecorder recorder,
    IPhraseTrackResultFactory results,
    IPhraseMetricsCalculator metrics,
    IPhraseReportFormatter formatter,
    TextWriter output) : IPhrasesCommand
{
    private const string DefaultCrate = "phrase-truth";

    private readonly ILabelledTrackReader _reader = reader;
    private readonly IAdjustedAnalysisFactory _adjusted = adjusted;
    private readonly ISectionLayoutFactory _layouts = layouts;
    private readonly PhraseTraceRecorder _recorder = recorder;
    private readonly IPhraseTrackResultFactory _results = results;
    private readonly IPhraseMetricsCalculator _metrics = metrics;
    private readonly IPhraseReportFormatter _formatter = formatter;
    private readonly TextWriter _output = output;

    public int Run(string[] args)
    {
        string crate = DefaultCrate;
        string? db = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--crate" && i + 1 < args.Length) crate = args[++i];
            else if (args[i] == "--db" && i + 1 < args.Length) db = args[++i];
            else throw new ArgumentException("usage: phrases [--crate NAME] [--db PATH]");
        }

        var tracks = _reader.ReadCrate(db ?? _reader.DefaultDbPath(), crate);
        var measured = new List<PhraseTrackResult>();
        foreach (var track in tracks)
        {
            if (track.MarkerSecs.Count == 0) { Skip(track, "no Memory markers (press M on each section change)"); continue; }
            var basic = _adjusted.Create(track);
            if (basic is null) { Skip(track, "no cached analysis (load it on a deck once)"); continue; }

            _recorder.Take();
            var layout = _layouts.Create(basic);
            if (layout.Grid.IsEmpty) { Skip(track, "empty beat grid"); continue; }

            var result = _results.Create(track.Title, layout.Grid, track.MarkerSecs, layout.Sections, _recorder.Take());
            measured.Add(result);
            _output.Write(_formatter.FormatTrack(result));
            _output.WriteLine();
        }

        _output.Write(_formatter.FormatMetrics(_metrics.Compute(measured)));
        return measured.Count == 0 ? 1 : 0;
    }

    private void Skip(LabelledTrack track, string reason) => _output.WriteLine($"-- skipped {track.Title}: {reason}");
}
