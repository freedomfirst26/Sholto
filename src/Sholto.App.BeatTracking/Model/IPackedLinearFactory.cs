namespace Sholto.App.BeatTracking.Model;

public interface IPackedLinearFactory
{
    /// <summary>Packs a row-major [outputs, inputs] weight (and optional bias) for the GEMM.</summary>
    PackedLinear Create(ReadOnlySpan<float> weight, int outputs, int inputs, ReadOnlySpan<float> bias);
}
