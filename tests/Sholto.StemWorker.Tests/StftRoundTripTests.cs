using Sholto.StemWorker.Dsp;
using Sholto.StemWorker.Dsp.Kernels;

namespace Sholto.StemWorker.Tests;

public sealed class StftRoundTripTests
{
    [Fact]
    public void Transform_then_inverse_returns_the_signal_away_from_the_edges_within_1e_5()
    {
        var options = new StemWorkerOptions { CpuThreads = 2 };
        var fft = new RealFft(HtdemucsShape.NFft);
        var stft = new Stft(fft, options);
        var inverse = new InverseStft(fft, options);
        // Band-limited on purpose: the network's spectrum has no Nyquist bin (bin 2048 is dropped, as in demucs), so
        // white noise cannot round-trip to 1e-5; a signal well under Nyquist can.
        var mix = new float[HtdemucsShape.Channels * HtdemucsShape.Segment];
        for (int i = 0; i < mix.Length; i++) mix[i] = (float)(0.5 * Math.Sin(i * 0.01) + 0.3 * Math.Sin(i * 0.7));
        var spectrum = new float[HtdemucsShape.SpectrumChannels * HtdemucsShape.Bins * HtdemucsShape.Frames];
        stft.Transform(mix, spectrum);

        // The network's spectrum output has one block per source; feed the transform back in as source 0, channel 1.
        var specOut = new float[HtdemucsShape.Sources * spectrum.Length];
        spectrum.CopyTo(specOut, 0);
        var wave = new float[HtdemucsShape.Sources * HtdemucsShape.Channels * HtdemucsShape.Segment];
        var scratch = inverse.CreateScratch();
        inverse.Compute(specOut, wave, 0, 1, scratch);

        // Away from the first and last frames, where demucs's zero frames break the overlap.
        for (int i = 2048; i < 340_000; i++)
            Assert.InRange(Math.Abs(mix[HtdemucsShape.Segment + i] - scratch.Output[i]), 0, 1e-5);
    }
}
