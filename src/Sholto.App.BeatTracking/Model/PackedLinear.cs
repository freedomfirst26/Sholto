namespace Sholto.App.BeatTracking.Model;

/// <summary>A linear layer (PyTorch [out, in] weight) packed into 16-column panels: [panel][k][16].
/// Built by <see cref="PackedLinearFactory"/>.</summary>
public sealed class PackedLinear(int inputs, int outputs, float[] data, float[]? bias)
{
    public int In { get; } = inputs;
    public int Out { get; } = outputs;
    public int Panels { get; } = (outputs + 15) / 16;
    public float[] Data { get; } = data;
    public float[]? Bias { get; } = bias;
}
