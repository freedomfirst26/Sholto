namespace Sholto.App.BeatTracking.Model;

/// <summary>Per-frame beat and downbeat logits.</summary>
public sealed record BeatLogits(float[] Beat, float[] Downbeat);
