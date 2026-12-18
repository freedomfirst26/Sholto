using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Kernels;

/// <summary>Span-level vector maths used by the network. Every call works on whole rows or buffers,
/// never one element, so the interface call is amortised over thousands of values.</summary>
public interface IVectorMath
{
    /// <summary>y[i] = exp(x[i]).</summary>
    void Exp(ReadOnlySpan<float> x, Span<float> y);

    /// <summary>Exact (erf) GELU in place.</summary>
    void Gelu(Span<float> x);

    /// <summary>GELU over the first <paramref name="count"/> values of a large buffer, split over threads.</summary>
    void GeluParallel(float[] data, int count, ParallelOptions options);

    /// <summary>1 / (1 + exp(-x)) in place.</summary>
    void Sigmoid(Span<float> x);

    /// <summary>Softmax numerator of one attention row: replaces row[j] by exp(row[j] - max) for j below
    /// <paramref name="valid"/> and zeroes the rest. Returns the sum of the exponentials.</summary>
    float ExpMinusMax(Span<float> row, int valid);

    /// <summary>RMSNorm per row: x / max(||x||, 1e-12) * sqrt(dim) * gamma.</summary>
    void RmsNorm(float[] x, float[] y, int rows, int dim, float[] gamma, ParallelOptions options);

    /// <summary>x = x * scale + shift per channel (the last axis), then GELU when <paramref name="gelu"/> is set.</summary>
    void ApplyAffine(float[] x, int rows, int channels, ChannelAffine affine, bool gelu, ParallelOptions options);
}
