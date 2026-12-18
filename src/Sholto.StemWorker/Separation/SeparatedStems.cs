namespace Sholto.StemWorker.Separation;

/// <summary>The four stems as eight channels, <c>[source * 2 + channel]</c> in the order drums, bass, other, vocals. Each
/// array holds at least <see cref="Length"/> samples.</summary>
public sealed record SeparatedStems(float[][] Channels, int Length);
