using Sholto.App.BeatTracking.Kernels;

namespace Sholto.App.BeatTracking.Model;

/// <summary>Pre-norm feed-forward residual: x += W2 gelu(W1 rmsnorm(x)).</summary>
public sealed class FeedForward(FeedForwardWeights weights, int dim, IGemm gemm, IVectorMath math)
{
    private readonly FeedForwardWeights _weights = weights;
    private readonly int _dim = dim;
    private readonly IGemm _gemm = gemm;
    private readonly IVectorMath _math = math;

    public void AddTo(float[] x, int rows, ActivationArena arena, ParallelOptions options)
    {
        int hiddenDim = _dim * 4;
        var normed = arena.Rent((long)rows * _dim);
        var hidden = arena.Rent((long)rows * hiddenDim);
        try
        {
            _math.RmsNorm(x, normed, rows, _dim, _weights.Gamma, options);
            _gemm.Linear(_weights.Expand, normed, 0, _dim, rows, hidden, 0, hiddenDim, false, options);
            _math.GeluParallel(hidden, rows * hiddenDim, options);
            _gemm.Linear(_weights.Contract, hidden, 0, hiddenDim, rows, x, 0, _dim, true, options);
        }
        finally
        {
            arena.Return(normed);
            arena.Return(hidden);
        }
    }
}
