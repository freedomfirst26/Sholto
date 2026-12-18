using Microsoft.Extensions.Options;

using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.BeatTracking.Frontend;
using Sholto.App.BeatTracking.Tracking;

namespace Sholto.App.BeatTracking.Tests;

/// <summary>The fixture WAV through resampler, log-mel, network and peak picking, against Beat This!'s own beats.
/// Synthetic audio is harsher than music, so the comparison has tolerances.</summary>
public sealed class PipelineGoldenTests
{
    private readonly RealModelFixture _model = new();

    [Fact]
    public void Fixture_beats_match_Beat_This_with_F_at_least_0_95_and_the_tempo_within_0_05()
    {
        var wav = File.ReadAllBytes(_model.Fixture("synth-124bpm.wav"));
        var samples = new float[(wav.Length - 44) / 2];
        for (int i = 0; i < samples.Length; i++) samples[i] = BitConverter.ToInt16(wav, 44 + 2 * i) / 32768f;
        var options = new ParallelOptions();

        var audio = new ResamplerFactory().Create(48000).Process(samples, options);
        var mel = new LogMelSpectrogram(new RealFft(), new MelFilterBankFactory()).Compute(audio, options, out int frames);
        var logits = new WindowedInference().Run(_model.Network, mel, frames, options);
        var beats = new PeakPicker().Pick(logits.Beat).Select(f => f / 50).ToArray();

        var expected = File.ReadLines(_model.Fixture("synth-124bpm.bt.beats"))
            .Select(l => double.Parse(l.Split('\t')[0], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        int matched = expected.Count(e => beats.Any(b => Math.Abs(b - e) <= 0.07));
        int matchedBack = beats.Count(b => expected.Any(e => Math.Abs(b - e) <= 0.07));
        double precision = matchedBack / (double)beats.Length, recall = matched / (double)expected.Length;
        Assert.True(2 * precision * recall / (precision + recall) >= 0.95);

        var fitter = new BeatTempoFitter(Options.Create(new BeatFitOptions()));
        Assert.Equal(124.01, new DetectedBeatsFactory(fitter).Create(beats, []).Bpm, 0.05);
    }
}
