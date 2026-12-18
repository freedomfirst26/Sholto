namespace Sholto.App.BeatTracking.Frontend;

/// <summary>The 128 triangular mel filters over the 513 FFT bins, stored as each filter's non-zero run:
/// <c>Weights[m]</c> starts at FFT bin <c>Starts[m]</c>.</summary>
public sealed class MelFilterBank(int[] starts, double[][] weights)
{
    public int[] Starts { get; } = starts;
    public double[][] Weights { get; } = weights;
    public int Count => Starts.Length;
}
