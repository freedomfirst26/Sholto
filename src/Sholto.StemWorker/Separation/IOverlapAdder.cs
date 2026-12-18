namespace Sholto.StemWorker.Separation;

public interface IOverlapAdder
{
    /// <summary>Adds one source and channel's segment (<c>sc = source * 2 + channel</c>). Different <c>sc</c> may be added
    /// concurrently.</summary>
    void AddChannel(int sc, SegmentPlan segment, float[] output);

    /// <summary>Adds the segment's weight to the divisor; once per segment, after its channels.</summary>
    void AddWeight(SegmentPlan segment);

    /// <summary>Divides by the summed weights, undoes the shift and the normalisation, and returns the 8 channels.</summary>
    SeparatedStems Finish(Dsp.Normalisation normalisation);
}
