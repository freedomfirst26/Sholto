namespace Sholto.App.BeatTracking.Model;

/// <summary>Per-channel scale and shift: an inference-time BatchNorm folded to y = x * Scale + Shift.</summary>
public sealed class ChannelAffine(float[] scale, float[] shift)
{
    public float[] Scale { get; } = scale;
    public float[] Shift { get; } = shift;
}
