namespace Sholto.StemWorker.Separation;

public interface ISegmentPlanner
{
    /// <summary>Plans the separation of a track of <paramref name="length"/> samples shifted by <paramref name="shiftOffset"/>.</summary>
    SeparationPlan Plan(int length, int shiftOffset);

    /// <summary>The triangular overlap weight of one segment, scaled to a maximum of 1.</summary>
    float[] Weights { get; }
}
