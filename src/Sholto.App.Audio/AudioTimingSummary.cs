namespace Sholto.App.Audio;

/// <summary>A copy of the router's callback timing counters since the device started.</summary>
/// <param name="Callbacks">Callbacks counted.</param>
/// <param name="LateCallbacks">Callbacks that arrived later than the allowed multiple of a buffer after the one before.</param>
/// <param name="MaxGapMs">Longest gap between two successive callbacks.</param>
/// <param name="BoundsMs">Upper bounds of the callback-duration buckets; one more bucket follows for everything at or past the last.</param>
/// <param name="Buckets">Callbacks per duration bucket.</param>
/// <param name="AudioThreadAllocatedBytes">Bytes the audio thread has allocated since its first callback; stays flat when the audio path allocates nothing. -1 when not measured.</param>
public sealed record AudioTimingSummary(long Callbacks, long LateCallbacks, double MaxGapMs, IReadOnlyList<double> BoundsMs, IReadOnlyList<long> Buckets,
    long AudioThreadAllocatedBytes = -1);
