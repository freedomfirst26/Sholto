namespace Sholto.App.BeatTracking.Model;

/// <summary>How a token matrix is cut into sequences: <see cref="Count"/> sequences of <see cref="Length"/>
/// tokens; token i of sequence s sits at row <c>s * SequenceStride + i * PositionStride</c>.</summary>
public readonly record struct SequenceLayout(int Count, int Length, int SequenceStride, int PositionStride)
{
    public int Row(int sequence, int position) => sequence * SequenceStride + position * PositionStride;
}
