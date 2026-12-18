using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Analysis.Stages;

/// <summary>
/// Computes a <see cref="BasicAnalysis"/> from a decoded track: waveform peaks plus
/// BPM/beats/downbeats from the beat analyser, synthesized into a
/// constant-spacing beatgrid. Was previously a static factory method on
/// <see cref="BasicAnalysis"/> itself; split out so the four collaborators below
/// can be substituted by a test/Bench harness.
/// </summary>
public sealed class BasicAnalysisStage(
    IBeatAnalyzer beatAnalyzer,
    IWaveformPeakAnalyzer peakAnalyzer,
    IWaveformDetailAnalyzer detailAnalyzer,
    IBeatgridAnalyzer beatgridAnalyzer,
    IAnalysisReporter reporter,
    IBackgroundWork? background = null) : IBasicAnalysisStage
{
    // The peaks are CPU work that must yield to the audio thread: idle threads, not the shared pool.
    private readonly IBackgroundWork _background = background ?? new PoolBackgroundWork();
    private readonly IBeatAnalyzer _beatAnalyzer = beatAnalyzer;
    private readonly IWaveformPeakAnalyzer _peakAnalyzer = peakAnalyzer;
    private readonly IWaveformDetailAnalyzer _detailAnalyzer = detailAnalyzer;
    private readonly IBeatgridAnalyzer _beatgridAnalyzer = beatgridAnalyzer;
    private readonly IAnalysisReporter _reporter = reporter;

    public bool IsAvailable => true;

    /// <summary>
    /// Build waveform peaks from the decoded samples and run the beat analysis
    /// step for BPM + beats + downbeats. Reports progress through the reporter
    /// this instance was constructed with.
    /// </summary>
    public Task<BasicAnalysis> RunAsync(
        DecodedTrack track,
        CancellationToken ct = default) =>
        Begin(track.FilePath, ct).CompleteAsync(track);

    /// <summary>Mark the beat step as running and return at once. The beat analyser works on the decoded samples,
    /// so it starts in <see cref="IBasicAnalysisRequest.CompleteAsync"/>, not here.</summary>
    public IBasicAnalysisRequest Begin(string filePath, CancellationToken ct = default)
    {
        _reporter.Running(filePath, AnalysisSteps.Beats);
        return new BasicAnalysisRequest(track => CompleteAsync(track, ct));
    }

    private async Task<BasicAnalysis> CompleteAsync(DecodedTrack track, CancellationToken ct)
    {
        // The beat analyser and the peaks share no data, so they run side by side.
        var beatsTask = _beatAnalyzer.AnalyzeAsync(track, ct);
        var filePath = track.FilePath;
        var stereoSamples = track.StereoSamples;
        var sampleRate = track.SampleRate;
        var channels = track.Channels;

        // Peaks (CPU, ~0.6 s on a 6 min track) run beside the beat analyser: serial, the peaks would be 0.6 s
        // added to the beat grid's wait.
        var peaksTask = _background.RunAsync(() =>
        {
            _reporter.Running(filePath, AnalysisSteps.Waveform);
            try
            {
                // The fine detail rides on the peaks; the peaks themselves (sections, vocals read them) are untouched.
                var computed = _peakAnalyzer.Compute(stereoSamples, channels, sampleRate) with
                {
                    Detail = _detailAnalyzer.Compute(stereoSamples, channels, sampleRate),
                };
                _reporter.Complete(filePath, AnalysisSteps.Waveform);
                return computed;
            }
            catch (Exception ex)
            {
                _reporter.Failed(filePath, AnalysisSteps.Waveform, ex.Message);
                throw;
            }
        }, ct);

        // Only the beat step and the grid are inside this try, so a catch here always means Beats failed.
        // Peaks failures are reported as Waveform by the lambda above and surface at the await below.
        double bpm;
        double[] beats;
        double[] downbeats;
        double[] rawBeats, rawDownbeats;
        GridHealth? health;
        try
        {
            (bpm, rawBeats, rawDownbeats) = await beatsTask;

            // Replace the beat analysis step's raw beat + downbeat detections
            // with a constant-spacing beatgrid derived from the song's BPM and
            // the densest-cluster phase anchor. Every Nth synthesized beat is a
            // synthesized downbeat by construction — guarantees the waveform's
            // small beat ticks always coincide with the tall downbeat bars, and
            // gives sync / quantised-loops a single canonical grid.
            double durationSec = stereoSamples.Length / (double)Math.Max(channels, 1) / Math.Max(sampleRate, 1);
            var grid = _beatgridAnalyzer.FromDetections(bpm, rawBeats, rawDownbeats, durationSec);
            (beats, downbeats) = grid.Materialise();
            health = _beatgridAnalyzer.MeasureHealth(grid, rawBeats);

            _reporter.Complete(filePath, AnalysisSteps.Beats,
                $"{bpm:F1} BPM, {downbeats.Length} downbeats / {beats.Length} beats (from {rawDownbeats.Length}/{rawBeats.Length} raw)"
                + (health is null ? "" : "; " + health.Describe(grid.Bpm)));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Superseded by a newer load: not a failure, and not still running either.
            _reporter.Cancelled(filePath, AnalysisSteps.Beats);
            if (_reporter.ReportFor(filePath).Steps.TryGetValue(AnalysisSteps.Waveform, out var waveform)
                && waveform.State == AnalysisState.Running)
                _reporter.Cancelled(filePath, AnalysisSteps.Waveform);
            throw;
        }
        catch (Exception ex)
        {
            _reporter.Failed(filePath, AnalysisSteps.Beats, ex.Message);
            throw;
        }

        return new BasicAnalysis(await peaksTask, bpm, beats, downbeats, rawBeats, rawDownbeats, health);
    }
}
