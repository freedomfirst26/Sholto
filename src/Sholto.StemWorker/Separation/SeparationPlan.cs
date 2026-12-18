namespace Sholto.StemWorker.Separation;

/// <summary>The shift and split arithmetic of demucs's <c>apply_model</c> (shifts=1, split, overlap 0.25) for one track.</summary>
public sealed record SeparationPlan(int Length, int ShiftOffset, int ShiftedLength, IReadOnlyList<SegmentPlan> Segments);
