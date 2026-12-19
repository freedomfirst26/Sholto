namespace Sholto.App.Audio.Scheduling;

/// <summary>How the audio callback thread is ranked above everything else, supplied via <c>IOptions&lt;AudioPriorityOptions&gt;</c>.</summary>
public sealed class AudioPriorityOptions
{
    /// <summary>Promote the audio thread. The Host sets it from <c>SHOLTO_AUDIO_PRIORITY=0</c> (the A/B baseline).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The real-time (SCHED_RR) priority asked of rtkit; clamped to the most it allows (20 on a stock desktop).</summary>
    public int RealtimePriority { get; set; } = 20;

    /// <summary>The nice value asked of rtkit when real-time is refused; clamped to its minimum (-15 on a stock desktop).</summary>
    public int FallbackNice { get; set; } = -15;

    /// <summary>The CPU time a real-time thread may use without sleeping before the kernel kills the process (RLIMIT_RTTIME), in
    /// microseconds. rtkit requires it to be set and to be at most 200000.</summary>
    public long RtTimeLimitMicroseconds { get; set; } = 200_000;

    /// <summary>The MMCSS task the audio thread joins on Windows (a key under the Multimedia SystemProfile Tasks registry).</summary>
    public string MmcssTask { get; set; } = "Pro Audio";
}
