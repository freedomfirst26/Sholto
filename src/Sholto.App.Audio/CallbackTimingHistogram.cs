namespace Sholto.App.Audio;

/// <summary>A fixed-width histogram of how long (or how far apart) audio callbacks are, in milliseconds. One writer, the audio
/// thread, calls <see cref="Record"/>; any thread may call <see cref="Snapshot"/>. Everything is allocated in the constructor and
/// <see cref="Record"/> allocates nothing and takes no lock. Bucket <c>i</c> holds values from <c>i</c> to <c>i + 1</c> bucket widths;
/// one more bucket on the end holds everything at or past the range.</summary>
internal sealed class CallbackTimingHistogram
{
    private readonly long[] _buckets;
    private readonly double _bucketWidthMs;
    private readonly double _bucketsPerMs;
    private readonly double _rangeMs;
    private long _misses;
    private double _maxMs;

    public CallbackTimingHistogram(double bucketWidthMs, int bucketCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(bucketWidthMs, 0.0);
        ArgumentOutOfRangeException.ThrowIfLessThan(bucketCount, 1);
        _bucketWidthMs = bucketWidthMs;
        _bucketsPerMs = 1.0 / bucketWidthMs;
        _rangeMs = bucketWidthMs * bucketCount;
        _buckets = new long[bucketCount + 1];
    }

    /// <summary>Counts one value, and counts it as a miss when <paramref name="miss"/> is set. Audio thread only.</summary>
    public void Record(double valueMs, bool miss)
    {
        var index = valueMs >= _rangeMs ? _buckets.Length - 1 : valueMs > 0 ? (int)(valueMs * _bucketsPerMs) : 0;
        Interlocked.Increment(ref _buckets[index]);
        if (miss) Interlocked.Increment(ref _misses);
        if (valueMs > Volatile.Read(ref _maxMs)) Volatile.Write(ref _maxMs, valueMs);
    }

    /// <summary>A copy of the counts so far, from any thread. Allocates the copy, so never call it from the audio thread.</summary>
    public CallbackTimingSnapshot Snapshot()
    {
        var copy = new long[_buckets.Length];
        for (var i = 0; i < copy.Length; i++) copy[i] = Interlocked.Read(ref _buckets[i]);
        return new CallbackTimingSnapshot(_bucketWidthMs, copy, Interlocked.Read(ref _misses), Volatile.Read(ref _maxMs));
    }
}
