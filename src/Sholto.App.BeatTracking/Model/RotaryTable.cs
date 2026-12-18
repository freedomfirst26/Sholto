namespace Sholto.App.BeatTracking.Model;

/// <summary>Cosine and sine of position x frequency for the interleaved rotary embedding: [position][16].</summary>
public sealed class RotaryTable(float[] cos, float[] sin, int maxPosition)
{
    public const int Pairs = 16;

    public float[] Cos { get; } = cos;
    public float[] Sin { get; } = sin;
    public int MaxPosition { get; } = maxPosition;
}
