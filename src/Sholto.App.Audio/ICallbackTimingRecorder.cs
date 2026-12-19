namespace Sholto.App.Audio;

/// <summary>What the audio callback tells the timing measurement: when it started, and when it finished. Both run on the audio
/// thread and allocate nothing; the clock reads are the caller's.</summary>
internal interface ICallbackTimingRecorder
{
    /// <summary>A callback has started at <paramref name="nowTicks"/> and will fill <paramref name="frames"/> frames: records the gap
    /// since the previous start.</summary>
    void Arrived(long nowTicks, int frames);

    /// <summary>The callback that started at <paramref name="startedTicks"/> has finished: records how long it took.</summary>
    void Finished(long startedTicks, long finishedTicks, int frames);

    /// <summary>A copy of everything recorded so far, from any thread (allocates).</summary>
    AudioTimingSummary Summary();
}
