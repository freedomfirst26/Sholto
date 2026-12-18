using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stores;
using Sholto.Data;

namespace Sholto.App.Analysis.Analyzers;

/// <summary>
/// Decorator: fills in the fine waveform of an analysis that came from a stored blob made before it
/// existed (basic-analysis version 5). The beats, BPM and peaks are kept as stored, so no Beat This! re-run
/// and no change to the grid; only <see cref="WaveformDetail"/> is computed, from the samples the load has
/// already decoded (about 0.1 to 0.2 s of background CPU), then the row is written back. An analysis that
/// already has detail passes through untouched.
/// </summary>
public sealed class DetailBackfillAnalysisDecorator(
    IAnalysisProvider inner,
    IWaveformDetailAnalyzer detailAnalyzer,
    IBackgroundWork background,
    IBasicAnalysisStore store,
    ILogFactory logs) : IAnalysisProvider
{
    private readonly IAnalysisProvider _inner = inner;
    private readonly IWaveformDetailAnalyzer _detailAnalyzer = detailAnalyzer;
    private readonly IBackgroundWork _background = background;
    private readonly IBasicAnalysisStore _store = store;
    private readonly ILog _log = logs.Create("AnalysisProvider");

    public Task<BasicAnalysis> GetAsync(DecodedTrack track, CancellationToken ct = default) =>
        Begin(track.FilePath, ct).CompleteAsync(track);

    public IBasicAnalysisRequest Begin(string filePath, CancellationToken ct = default)
    {
        var inner = _inner.Begin(filePath, ct);
        return new BasicAnalysisRequest(async track => await FillAsync(track, await inner.CompleteAsync(track), ct));
    }

    public Task<BasicAnalysis> RecomputeAsync(DecodedTrack track, CancellationToken ct = default) =>
        _inner.RecomputeAsync(track, ct);

    private async Task<BasicAnalysis> FillAsync(DecodedTrack track, BasicAnalysis analysis, CancellationToken ct)
    {
        if (analysis.Peaks.Detail is not null || analysis.Peaks.Min.Length == 0 || track.StereoSamples.Length == 0)
            return analysis;

        WaveformDetail detail;
        try
        {
            detail = await _background.RunAsync(
                () => _detailAnalyzer.Compute(track.StereoSamples, track.Channels, track.SampleRate), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The stored analysis is still good; the deck just draws the plain waveform.
            _log.Error($"waveform detail backfill failed: {ex.Message}");
            return analysis;
        }

        var filled = analysis with { Peaks = analysis.Peaks with { Detail = detail } };
        try { await _store.PutAsync(track.FilePath, filled); }
        catch (Exception ex) { _log.Error($"detail backfill to {_store.Name} failed: {ex.Message}"); }
        return filled;
    }
}
