namespace Sholto.StemWorker.Separation;

/// <summary>One network segment: where it starts in the shifted signal, how much of it is real, where its input is read
/// from in the zero-padded track and how much of the network output's centre is kept.</summary>
public sealed record SegmentPlan(int Start, int ChunkLength, int ReadStart, int Trim);
