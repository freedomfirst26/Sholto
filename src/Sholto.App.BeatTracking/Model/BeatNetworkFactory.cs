using Sholto.App.BeatTracking.Kernels;

namespace Sholto.App.BeatTracking.Model;

/// <summary>Wires the layers of the network around a set of weights.</summary>
public sealed class BeatNetworkFactory(IGemm gemm, IVectorMath math, IAttentionKernel attention, IRotaryTableFactory rotaries) : IBeatNetworkFactory
{
    private const int MaxFrames = 1500;
    private const int Dim = 512;

    private readonly IGemm _gemm = gemm;
    private readonly IVectorMath _math = math;
    private readonly IAttentionKernel _attention = attention;
    private readonly IRotaryTableFactory _rotaries = rotaries;

    public IBeatNetwork Create(BeatModelWeights weights)
    {
        var rotary = _rotaries.Create(weights.RotaryFrequencies, MaxFrames);
        var blocks = weights.Blocks.Select(b => new FrontendBlock(
            b,
            new PartialAttention(b.AttentionFrequency, b.Channels, rotary, _gemm, _math, _attention),
            new FeedForward(b.FeedForwardFrequency, b.Channels, _gemm, _math),
            new PartialAttention(b.AttentionTime, b.Channels, rotary, _gemm, _math, _attention),
            new FeedForward(b.FeedForwardTime, b.Channels, _gemm, _math),
            _gemm, _math)).ToArray();
        var attention = weights.Attention.Select(a => new PartialAttention(a, Dim, rotary, _gemm, _math, _attention)).ToArray();
        var feedForward = weights.FeedForward.Select(f => new FeedForward(f, Dim, _gemm, _math)).ToArray();
        return new BeatNetwork(weights, blocks, attention, feedForward, _gemm, _math, MaxFrames);
    }
}
