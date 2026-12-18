namespace Sholto.App.BeatTracking.Model;

/// <summary>One attention layer: RMSNorm gamma, the fused q/k/v projection, the per-head gate and the output projection.</summary>
public sealed record AttentionWeights(float[] Gamma, PackedLinear Qkv, PackedLinear Gates, PackedLinear Out);
