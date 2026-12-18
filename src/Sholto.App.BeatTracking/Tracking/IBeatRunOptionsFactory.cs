namespace Sholto.App.BeatTracking.Tracking;

public interface IBeatRunOptionsFactory
{
    /// <summary>The parallelism of one run: cores minus one for a deck load, the idle scheduler's threads for a batch.</summary>
    ParallelOptions Create(bool inBatch, CancellationToken ct);
}
