namespace Sholto.App.Audio;

/// <summary>Times the audio callback against its deadline, the buffer period (the frames it fills at the device's sample rate), and
/// times the gaps between one callback's start and the next. A callback that takes longer than its period is a miss; a gap of more
/// than the allowed number of periods is a late wake-up. Also tracks what the audio thread has allocated, which should stay flat.</summary>
internal sealed class CallbackTimingRecorder : ICallbackTimingRecorder
{
    private readonly CallbackTimingHistogram _duration;
    private readonly CallbackTimingHistogram _gaps;
    private readonly double _msPerTick;
    private readonly double _msPerFrame;
    private readonly double _lateGapMultiple;
    // Audio thread writes, any thread reads.
    private bool _hasArrived;
    private long _lastArrival;
    private double _deadlineMs;
    private long _allocatedAtFirstCallback = -1;
    private long _allocatedNow;

    public CallbackTimingRecorder(CallbackTimingHistogram duration, CallbackTimingHistogram gaps, int sampleRate, long ticksPerSecond,
        double lateGapBufferMultiple)
    {
        _duration = duration;
        _gaps = gaps;
        _msPerTick = 1000.0 / ticksPerSecond;
        _msPerFrame = sampleRate > 0 ? 1000.0 / sampleRate : 0;
        _lateGapMultiple = lateGapBufferMultiple;
    }

    public void Arrived(long nowTicks, int frames)
    {
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        if (_allocatedAtFirstCallback < 0) Interlocked.Exchange(ref _allocatedAtFirstCallback, allocated);
        Interlocked.Exchange(ref _allocatedNow, allocated);
        var hadArrived = _hasArrived;
        var last = _lastArrival;
        _hasArrived = true;
        _lastArrival = nowTicks;
        if (!hadArrived || frames <= 0 || _msPerFrame <= 0) return;
        var gapMs = (nowTicks - last) * _msPerTick;
        _gaps.Record(gapMs, gapMs > frames * _msPerFrame * _lateGapMultiple);
    }

    public void Finished(long startedTicks, long finishedTicks, int frames)
    {
        var elapsedMs = (finishedTicks - startedTicks) * _msPerTick;
        var deadlineMs = frames * _msPerFrame;
        _duration.Record(elapsedMs, deadlineMs > 0 && elapsedMs > deadlineMs);
        if (deadlineMs > 0) Volatile.Write(ref _deadlineMs, deadlineMs);
    }

    public AudioTimingSummary Summary()
    {
        var first = Interlocked.Read(ref _allocatedAtFirstCallback);
        var allocated = first < 0 ? 0 : Math.Max(0, Interlocked.Read(ref _allocatedNow) - first);
        return new AudioTimingSummary(_duration.Snapshot(), _gaps.Snapshot(), Volatile.Read(ref _deadlineMs), allocated);
    }
}
