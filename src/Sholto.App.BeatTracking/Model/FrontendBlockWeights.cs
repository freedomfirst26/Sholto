namespace Sholto.App.BeatTracking.Model;

/// <summary>One front-end block. <see cref="Conv"/> holds the (2 x 3) strided convolution as six
/// [2c, c] matrices indexed <c>freqTap * 3 + timeTap</c>.</summary>
public sealed record FrontendBlockWeights(
    int Channels,
    AttentionWeights AttentionFrequency, FeedForwardWeights FeedForwardFrequency,
    AttentionWeights AttentionTime, FeedForwardWeights FeedForwardTime,
    PackedLinear[] Conv, ChannelAffine Norm);
