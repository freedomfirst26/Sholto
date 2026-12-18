using Sholto.StemWorker.Dsp;

namespace Sholto.StemWorker.Separation;

/// <summary>Weighted overlap-add of the segments' stems, then the centre-trim, shift removal and de-normalisation.</summary>
public sealed class OverlapAdder(SeparationPlan plan, float[] weights) : IOverlapAdder
{
    private readonly SeparationPlan _plan = plan;
    private readonly float[] _weights = weights;
    private readonly float[][] _accumulated = Enumerable.Range(0, HtdemucsShape.Sources * HtdemucsShape.Channels)
        .Select(_ => new float[plan.ShiftedLength]).ToArray();
    private readonly float[] _sumWeights = new float[plan.ShiftedLength];

    public void AddChannel(int sc, SegmentPlan segment, float[] output)
    {
        var acc = _accumulated[sc];
        for (int i = 0; i < segment.ChunkLength; i++)
            acc[segment.Start + i] += _weights[i] * output[segment.Trim + i];
    }

    public void AddWeight(SegmentPlan segment)
    {
        for (int i = 0; i < segment.ChunkLength; i++) _sumWeights[segment.Start + i] += _weights[i];
    }

    public SeparatedStems Finish(Normalisation normalisation)
    {
        int skip = HtdemucsShape.MaxShift - _plan.ShiftOffset;
        foreach (var acc in _accumulated)
        {
            // In place: the source index is never below the destination index.
            for (int i = 0; i < _plan.Length; i++)
                acc[i] = normalisation.Restore(acc[i + skip] / _sumWeights[i + skip]);
        }
        return new SeparatedStems(_accumulated, _plan.Length);
    }
}
