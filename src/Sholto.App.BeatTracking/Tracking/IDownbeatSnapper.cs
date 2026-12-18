namespace Sholto.App.BeatTracking.Tracking;

public interface IDownbeatSnapper
{
    /// <summary>Moves each downbeat to the nearest beat, then returns the distinct results in order.
    /// With no beats there are no downbeats.</summary>
    double[] Snap(IReadOnlyList<double> beats, IReadOnlyList<double> downbeats);
}
