namespace Sholto.App.BeatTracking.Model;

/// <summary>Everything the network needs, packed and ready. Built by <see cref="Weights.BeatModelWeightsFactory"/>;
/// holds no unpacked copy of any layer.</summary>
public sealed record BeatModelWeights(
    StemWeights Stem,
    FrontendBlockWeights[] Blocks,
    PackedLinear Projection,
    AttentionWeights[] Attention,
    FeedForwardWeights[] FeedForward,
    float[] FinalGamma,
    PackedLinear Head,
    float[] RotaryFrequencies);
