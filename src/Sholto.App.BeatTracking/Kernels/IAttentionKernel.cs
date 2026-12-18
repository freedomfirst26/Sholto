using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Kernels;

/// <summary>Scaled dot-product attention over many independent sequences, with a per-head output gate.</summary>
public interface IAttentionKernel
{
    /// <summary>Reads q (already rotated and scaled by 1/sqrt(32)), k and v from <paramref name="qkv"/> (rows of
    /// 3 x dim: q, k, v, each head-major with 32 values per head) and writes softmax(q k^T) v times the per-head
    /// gate into <paramref name="output"/> (rows of dim). Heads are dim / 32.</summary>
    void Attend(float[] qkv, float[] gates, float[] output, SequenceLayout sequences, int dim,
        ActivationArena arena, ParallelOptions options);
}
