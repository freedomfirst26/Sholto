using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.Analysis.Analyzers.Waveform;

/// <summary>Default <see cref="IWaveformDetailAnalyzer"/>. Splits the mono mix with the same band splitter
/// as the peaks (so the waveform still matches what the EQ knobs cut), runs each band's magnitude through a
/// causal envelope follower at audio rate (instant attack, exponential release), takes the largest value per
/// column and stores it as a byte against the band's track maximum. Nothing is smoothed symmetrically, so a
/// kick's leading edge stays within a column of the transient.</summary>
public sealed class WaveformDetailAnalyzer(
    IWaveformBandSplitterFactory bandSplitters,
    IOptions<WaveformDetailOptions> options) : IWaveformDetailAnalyzer
{
    private readonly IWaveformBandSplitterFactory _bandSplitters = bandSplitters;
    private readonly WaveformDetailOptions _options = options.Value;

    public WaveformDetail Compute(float[] samples, int channels, int sampleRate)
    {
        int perColumn = Math.Max(1, _options.SamplesPerColumn);
        int frameCount = channels <= 0 ? 0 : samples.Length / channels;
        int columns = (frameCount + perColumn - 1) / perColumn;
        if (columns == 0) return new WaveformDetail([], [], [], perColumn, sampleRate);

        var bands = _bandSplitters.Create(sampleRate);
        float decayLow = Decay(_options.LowReleaseMs, sampleRate);
        float decayMid = Decay(_options.MidReleaseMs, sampleRate);
        float decayHigh = Decay(_options.HighReleaseMs, sampleRate);

        var low = new float[columns];
        var mid = new float[columns];
        var high = new float[columns];
        float envLow = 0f, envMid = 0f, envHigh = 0f;

        for (int c = 0; c < columns; c++)
        {
            int start = c * perColumn;
            int end = Math.Min(start + perColumn, frameCount);
            float colLow = 0f, colMid = 0f, colHigh = 0f;
            for (int f = start; f < end; f++)
            {
                float mono = 0f;
                int baseIdx = f * channels;
                for (int ch = 0; ch < channels; ch++) mono += samples[baseIdx + ch];
                mono /= channels;

                bands.Split(mono, out float l, out float m, out float h);
                envLow = l > envLow ? l : envLow * decayLow;
                envMid = m > envMid ? m : envMid * decayMid;
                envHigh = h > envHigh ? h : envHigh * decayHigh;
                if (envLow > colLow) colLow = envLow;
                if (envMid > colMid) colMid = envMid;
                if (envHigh > colHigh) colHigh = envHigh;
            }
            low[c] = colLow;
            mid[c] = colMid;
            high[c] = colHigh;
        }

        return new WaveformDetail(Quantise(low), Quantise(mid), Quantise(high), perColumn, sampleRate);
    }

    /// <summary>Per-sample multiplier that takes the envelope down by 1/e over <paramref name="releaseMs"/>.</summary>
    private float Decay(float releaseMs, int sampleRate) =>
        releaseMs <= 0f ? 0f : MathF.Exp(-1f / (releaseMs * 0.001f * sampleRate));

    private byte[] Quantise(float[] band)
    {
        float max = 0f;
        for (int i = 0; i < band.Length; i++)
            if (band[i] > max) max = band[i];
        var bytes = new byte[band.Length];
        if (max <= 0f) return bytes;
        float scale = 255f / max;
        for (int i = 0; i < band.Length; i++)
            bytes[i] = (byte)Math.Clamp((int)MathF.Round(band[i] * scale), 0, 255);
        return bytes;
    }
}
