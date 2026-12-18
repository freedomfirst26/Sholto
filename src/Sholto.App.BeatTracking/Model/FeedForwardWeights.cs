namespace Sholto.App.BeatTracking.Model;

/// <summary>One feed-forward layer: RMSNorm gamma, expand to 4 x dim, contract back.</summary>
public sealed record FeedForwardWeights(float[] Gamma, PackedLinear Expand, PackedLinear Contract);
