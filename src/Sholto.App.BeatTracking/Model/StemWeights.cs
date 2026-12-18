namespace Sholto.App.BeatTracking.Model;

/// <summary>The input stage: BatchNorm over the 128 mel bins, the (4 x 3) strided convolution [32, 4, 3], BatchNorm over its channels.</summary>
public sealed record StemWeights(ChannelAffine MelNorm, float[] Conv, ChannelAffine ConvNorm);
