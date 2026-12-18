// Independent C# implementation of the Beat This! beat and downbeat network
// (Foscarin, Schluter and Widmer, "Beat This! Accurate beat tracking without DBN postprocessing", ISMIR 2024;
// https://github.com/CPJKU/beat_this). It loads the MIT-licensed Beat This! "final0" weights, converted to
// the Sholto .sbm file format. The architecture follows the published paper; no Beat This! source code is
// copied. Beat This! is Copyright (c) 2024 Institute of Computational Perception, JKU Linz, MIT licence.
// See THIRD-PARTY-NOTICES.md for the full notice.

using Microsoft.Extensions.Options;

using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.BeatTracking.Frontend;
using Sholto.App.BeatTracking.Weights;

namespace Sholto.App.BeatTracking.Tracking;

/// <summary>Beat and downbeat detection in process: downmix, resample to 22,050 Hz, log-mel, the network over
/// overlapping windows, peak picking. One run at a time by default, since a run already uses every core.</summary>
public sealed class NeuralBeatAnalyzer : IBeatAnalyzer
{
    private const int Fps = 50;

    private readonly IBeatNetworkLoader _loader;
    private readonly IResamplerFactory _resamplers;
    private readonly ILogMelSpectrogram _mel;
    private readonly IWindowedInference _windows;
    private readonly IPeakPicker _peaks;
    private readonly IDownbeatSnapper _snapper;
    private readonly IDetectedBeatsFactory _detected;
    private readonly IBeatRunOptionsFactory _runOptions;
    private readonly IBatchRunContext _batch;
    private readonly IBackgroundWork _background;
    private readonly SemaphoreSlim _gate;

    public NeuralBeatAnalyzer(
        IBeatNetworkLoader loader, IResamplerFactory resamplers, ILogMelSpectrogram mel, IWindowedInference windows,
        IPeakPicker peaks, IDownbeatSnapper snapper, IDetectedBeatsFactory detected, IBeatRunOptionsFactory runOptions,
        IBatchRunContext batch, IBackgroundWork background, IOptions<BeatTrackerOptions> options)
    {
        _loader = loader;
        _resamplers = resamplers;
        _mel = mel;
        _windows = windows;
        _peaks = peaks;
        _snapper = snapper;
        _detected = detected;
        _runOptions = runOptions;
        _batch = batch;
        _background = background;
        _gate = new SemaphoreSlim(Math.Max(1, options.Value.MaxConcurrentRuns));
    }

    public async Task<DetectedBeats> AnalyzeAsync(DecodedTrack track, CancellationToken ct = default)
    {
        bool inBatch = _batch.InBatch;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            // A batch run goes on the idle-priority threads; a deck load on the shared pool.
            return inBatch
                ? await _background.RunAsync(() => Run(track, true, ct), ct).ConfigureAwait(false)
                : await Task.Run(() => Run(track, false, ct), ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private DetectedBeats Run(DecodedTrack track, bool inBatch, CancellationToken ct)
    {
        var options = _runOptions.Create(inBatch, ct);
        var network = _loader.Load(ct);
        try
        {
            var mono = Downmix(track.StereoSamples, Math.Max(track.Channels, 1));
            var audio = _resamplers.Create(track.SampleRate).Process(mono, options);
            var spectrogram = _mel.Compute(audio, options, out int frames);
            var logits = _windows.Run(network, spectrogram, frames, options);
            var beats = _peaks.Pick(logits.Beat).Select(f => f / Fps).ToArray();
            var downbeats = _snapper.Snap(beats, _peaks.Pick(logits.Downbeat).Select(f => f / Fps).ToArray());
            return _detected.Create(beats, downbeats);
        }
        finally
        {
            network.TrimMemory();
        }
    }

    private float[] Downmix(float[] samples, int channels)
    {
        if (channels == 1) return samples;
        var mono = new float[samples.Length / channels];
        for (int i = 0; i < mono.Length; i++)
        {
            float sum = 0;
            for (int c = 0; c < channels; c++) sum += samples[i * channels + c];
            mono[i] = sum / channels;
        }
        return mono;
    }
}
