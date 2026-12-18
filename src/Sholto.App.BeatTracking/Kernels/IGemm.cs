using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Kernels;

/// <summary>Matrix products against packed weights.</summary>
public interface IGemm
{
    /// <summary>C[r, j] (+)= sum_k A[r, k] * W[j, k] + bias[j] for r in [0, m). A and C are row-major with row
    /// strides <paramref name="lda"/> and <paramref name="ldc"/>, starting at the given offsets. With
    /// <paramref name="accumulate"/> the result is added to C, otherwise it replaces it.</summary>
    void Linear(PackedLinear weights, float[] a, int aOffset, int lda, int m, float[] c, int cOffset, int ldc,
        bool accumulate, ParallelOptions options);
}
