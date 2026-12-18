using Sholto.StemWorker.Dsp;

namespace Sholto.StemWorker.Separation;

public sealed class SegmentPlanner : ISegmentPlanner
{
    public SegmentPlanner()
    {
        const int seg = HtdemucsShape.Segment;
        var w = new float[seg];
        int half = seg / 2;
        for (int i = 0; i < half; i++) w[i] = i + 1;
        for (int i = half; i < seg; i++) w[i] = seg - i;
        float max = w.Max();
        for (int i = 0; i < seg; i++) w[i] /= max;
        Weights = w;
    }

    public float[] Weights { get; }

    public SeparationPlan Plan(int length, int shiftOffset)
    {
        if (length < 0) throw new ArgumentOutOfRangeException(nameof(length));
        if (shiftOffset < 0 || shiftOffset > HtdemucsShape.MaxShift) throw new ArgumentOutOfRangeException(nameof(shiftOffset));
        int shifted = length + HtdemucsShape.MaxShift - shiftOffset;
        var segments = new List<SegmentPlan>();
        for (int start = 0; start < shifted; start += HtdemucsShape.Stride)
        {
            int chunk = Math.Min(shifted - start, HtdemucsShape.Segment);
            int delta = HtdemucsShape.Segment - chunk;
            segments.Add(new SegmentPlan(start, chunk, shiftOffset + start - delta / 2, delta / 2));
        }
        return new SeparationPlan(length, shiftOffset, shifted, segments);
    }
}
