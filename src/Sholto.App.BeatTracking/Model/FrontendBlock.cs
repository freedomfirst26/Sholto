using Sholto.App.BeatTracking.Kernels;

namespace Sholto.App.BeatTracking.Model;

/// <summary>One front-end block: attention and feed-forward across the bins of each frame, the same across
/// the frames of each bin, then a (2 x 3) strided convolution, BatchNorm and GELU.
/// Tokens are laid out [bin][frame][channel]; the output is [bin / 2][frame][2 x channel].</summary>
public sealed class FrontendBlock(
    FrontendBlockWeights weights, PartialAttention attentionFrequency, FeedForward feedForwardFrequency,
    PartialAttention attentionTime, FeedForward feedForwardTime, IGemm gemm, IVectorMath math)
{
    private readonly FrontendBlockWeights _weights = weights;
    private readonly PartialAttention _attentionFrequency = attentionFrequency;
    private readonly FeedForward _feedForwardFrequency = feedForwardFrequency;
    private readonly PartialAttention _attentionTime = attentionTime;
    private readonly FeedForward _feedForwardTime = feedForwardTime;
    private readonly IGemm _gemm = gemm;
    private readonly IVectorMath _math = math;

    /// <summary>Transforms <paramref name="x"/> in place, then returns the pooled result (a new arena buffer;
    /// the caller returns <paramref name="x"/> to the arena).</summary>
    public float[] Forward(float[] x, int bins, int frames, ActivationArena arena, ParallelOptions options)
    {
        int rows = bins * frames, c = _weights.Channels;
        _attentionFrequency.AddTo(x, rows, new SequenceLayout(frames, bins, 1, frames), arena, options);
        _feedForwardFrequency.AddTo(x, rows, arena, options);
        _attentionTime.AddTo(x, rows, new SequenceLayout(bins, frames, frames, 1), arena, options);
        _feedForwardTime.AddTo(x, rows, arena, options);

        int outBins = bins / 2, c2 = 2 * c;
        var y = arena.Rent((long)outBins * frames * c2);
        for (int f = 0; f < outBins; f++)
        {
            int yOffset = f * frames * c2;
            for (int df = 0; df < 2; df++)
            {
                int xRow = (2 * f + df) * frames;
                _gemm.Linear(_weights.Conv[df * 3 + 1], x, xRow * c, c, frames, y, yOffset, c2, df == 1, options);
                _gemm.Linear(_weights.Conv[df * 3], x, xRow * c, c, frames - 1, y, yOffset + c2, c2, true, options);
                _gemm.Linear(_weights.Conv[df * 3 + 2], x, (xRow + 1) * c, c, frames - 1, y, yOffset, c2, true, options);
            }
        }
        _math.ApplyAffine(y, outBins * frames, c2, _weights.Norm, true, options);
        return y;
    }
}
