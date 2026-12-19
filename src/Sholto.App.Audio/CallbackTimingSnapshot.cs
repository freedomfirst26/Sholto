namespace Sholto.App.Audio;

/// <summary>A copy of a <see cref="CallbackTimingHistogram"/> and the percentile maths over it.</summary>
/// <param name="bucketWidthMs">Width of every bucket but the last.</param>
/// <param name="buckets">Count per bucket; the last bucket holds everything at or past the range.</param>
/// <param name="misses">Values the recorder counted as misses (over the deadline, or too late).</param>
/// <param name="maxMs">The largest value recorded.</param>
public sealed class CallbackTimingSnapshot(double bucketWidthMs, IReadOnlyList<long> buckets, long misses, double maxMs)
{
    // Keeps a product such as 0.999 * 1000 that lands a hair above 999 from asking for the 1000th value.
    private const double RankTolerance = 1e-9;

    public double BucketWidthMs { get; } = bucketWidthMs;

    public IReadOnlyList<long> Buckets { get; } = buckets;

    public long Misses { get; } = misses;

    public double MaxMs { get; } = maxMs;

    /// <summary>Values recorded.</summary>
    public long Count { get; } = buckets.Sum();

    public double P50Ms => PercentileMs(0.5);

    public double P99Ms => PercentileMs(0.99);

    public double P999Ms => PercentileMs(0.999);

    /// <summary>The value that <paramref name="fraction"/> of the recorded values were at or under, as the top edge of the bucket
    /// holding that rank, never above <see cref="MaxMs"/>. Values in the last bucket have no top edge, so they answer
    /// <see cref="MaxMs"/>. 0 when nothing has been recorded.</summary>
    public double PercentileMs(double fraction)
    {
        if (Count == 0) return 0;
        var rank = Math.Max(1L, (long)Math.Ceiling(fraction * Count - RankTolerance));
        long seen = 0;
        for (var i = 0; i < Buckets.Count; i++)
        {
            seen += Buckets[i];
            if (seen < rank) continue;
            return i == Buckets.Count - 1 ? MaxMs : Math.Min((i + 1) * BucketWidthMs, MaxMs);
        }
        return MaxMs;
    }
}
