using Microsoft.Extensions.Options;

namespace Sholto.App.BeatTracking.Tracking;

public sealed class BeatRunOptionsFactory(IOptions<BeatTrackerOptions> options) : IBeatRunOptionsFactory
{
    private readonly BeatTrackerOptions _options = options.Value;

    public ParallelOptions Create(bool inBatch, CancellationToken ct)
    {
        int threads = inBatch ? _options.BatchThreads : _options.MaxThreads;
        if (!inBatch && threads <= 0) threads = Math.Max(1, Environment.ProcessorCount - 1);
        // -1 (unlimited) lets the batch run use every thread of the background scheduler it is running on.
        return new ParallelOptions { MaxDegreeOfParallelism = threads <= 0 ? -1 : threads, CancellationToken = ct };
    }
}
