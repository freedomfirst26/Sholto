namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>Default <see cref="IWaveformBandScaler"/>. Pure computation — no
/// environment/filesystem/clock dependency — split out of
/// <see cref="WaveformBandScaling"/> purely so the render-time callers
/// (WaveformControl, MinimapControl) can be handed an instance instead of a
/// static type; it holds no state of its own.</summary>
public sealed class WaveformBandScaler : IWaveformBandScaler
{
    /// <summary>Calibrate against a whole track's band envelopes.
    /// <paramref name="percentile"/> (0..1) picks the reference level per band.
    /// <see cref="WaveformBandScaling.MaxTotal"/> is the largest summed-normalized
    /// column — divide the deck's half-height by it so the track's most intense
    /// moment fills the deck and everything else scales down from there.</summary>
    public WaveformBandScaling Calibrate(
        ReadOnlySpan<float> low, ReadOnlySpan<float> mid, ReadOnlySpan<float> high,
        float percentile = IWaveformBandScaler.DefaultPercentile)
    {
        float rL = MathF.Max(Percentile(low, percentile), 1e-4f);
        float rM = MathF.Max(Percentile(mid, percentile), 1e-4f);
        float rH = MathF.Max(Percentile(high, percentile), 1e-4f);

        float maxTotal = 1e-4f;
        for (int i = 0; i < low.Length; i++)
        {
            float t = Clamp01(low[i] / rL) + Clamp01(mid[i] / rM) + Clamp01(high[i] / rH);
            if (t > maxTotal) maxTotal = t;
        }
        return new WaveformBandScaling(rL, rM, rH, maxTotal);
    }

    private float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

    private float Percentile(ReadOnlySpan<float> data, float p)
    {
        if (data.Length == 0) return 0f;
        var copy = data.ToArray();
        Array.Sort(copy);
        int idx = (int)MathF.Round(p * (copy.Length - 1));
        return copy[Math.Clamp(idx, 0, copy.Length - 1)];
    }
}
