using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.Data;

namespace Sholto.App.Audio.Tests;

public class WaveformDetailAnalyzerTests
{
    private const int Rate = 48000;
    private const int KickEvery = 24000; // 120 BPM: a column boundary (24000 / 320 = 75)

    // Built the way AnalysisStackFactory composes it.
    private readonly IWaveformDetailAnalyzer _analyzer = new WaveformDetailAnalyzer(
        new WaveformBandSplitterFactory(new BiquadFactory(), Options.Create(new WaveformBandOptions())),
        Options.Create(new WaveformDetailOptions()));

    /// <summary>Mono kicks (a 60 Hz burst that peaks at the onset and decays over ~120 ms) every half second.</summary>
    private float[] KickTrain(int kicks)
    {
        var samples = new float[kicks * KickEvery];
        for (int k = 0; k < kicks; k++)
            for (int i = 0; i < KickEvery; i++)
            {
                double t = i / (double)Rate;
                samples[k * KickEvery + i] = (float)(0.9 * Math.Exp(-t / 0.12) * Math.Cos(2 * Math.PI * 60 * t));
            }
        return samples;
    }

    [Fact]
    public void Empty_samples_give_no_columns() =>
        Assert.Empty(_analyzer.Compute([], channels: 1, sampleRate: Rate).Low);

    [Fact]
    public void Columns_are_150_a_second_by_default()
    {
        var detail = _analyzer.Compute(new float[Rate * 2], channels: 1, sampleRate: Rate);
        Assert.Equal(300, detail.Columns);
        Assert.Equal(150.0, detail.ColumnsPerSecond, precision: 6);
    }

    [Fact]
    public void The_low_band_rises_within_one_column_of_every_kick_and_is_quiet_just_before_it()
    {
        var detail = _analyzer.Compute(KickTrain(8), channels: 1, sampleRate: Rate);
        const int onsetEvery = KickEvery / 320;
        for (int k = 1; k < 8; k++)
        {
            int onset = k * onsetEvery;
            int peakIndex = onset;
            for (int c = onset; c < onset + 20; c++)
                if (detail.Low[c] > detail.Low[peakIndex]) peakIndex = c;
            int peak = detail.Low[peakIndex];

            int rise = onset - 3;
            while (detail.Low[rise] < peak / 2) rise++;
            Assert.InRange(rise, onset - 1, onset + 1);
            Assert.True(detail.Low[onset - 3] < 0.4 * peak, $"kick {k}: {detail.Low[onset - 3]} before a peak of {peak}");
        }
    }

    [Fact]
    public void Bands_are_scaled_to_their_own_track_maximum()
    {
        var detail = _analyzer.Compute(KickTrain(4), channels: 1, sampleRate: Rate);
        Assert.Equal(255, detail.Low.Max());
    }
}
