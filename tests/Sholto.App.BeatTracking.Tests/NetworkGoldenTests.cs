using Sholto.App.BeatTracking.Tracking;

namespace Sholto.App.BeatTracking.Tests;

/// <summary>Needs the converted model file; fails with "fetch it with `just beat-model`" when it is missing.</summary>
public sealed class NetworkGoldenTests
{
    private readonly RealModelFixture _model = new();

    [Fact]
    public void Logits_for_the_fixture_spectrogram_match_Beat_This_within_1e_3()
    {
        var spectrogram = _model.ReadFloats("synth-124bpm.bt.spect.f32");
        var expected = _model.ReadFloats("synth-124bpm.bt.logits.f32"); // [beat frames][downbeat frames]
        int frames = spectrogram.Length / 128;

        var logits = new WindowedInference().Run(_model.Network, spectrogram, frames, new ParallelOptions());

        for (int t = 0; t < frames; t++)
        {
            Assert.InRange(Math.Abs(logits.Beat[t] - expected[t]), 0, 1e-3);
            Assert.InRange(Math.Abs(logits.Downbeat[t] - expected[frames + t]), 0, 1e-3);
        }
    }
}
