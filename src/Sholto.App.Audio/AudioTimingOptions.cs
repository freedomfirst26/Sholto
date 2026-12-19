namespace Sholto.App.Audio;

/// <summary>Audio-callback diagnostics, supplied via the standard <c>IOptions&lt;AudioTimingOptions&gt;</c>
/// pipeline. The Host turns <see cref="Enabled"/> off with <c>SHOLTO_AUDIO_TIMING=0</c> (<c>AudioTimingOptionsFactory</c>).</summary>
public sealed class AudioTimingOptions
{
    /// <summary>Record how long each output-router callback takes and how late each one arrives, log a summary every
    /// <see cref="ReportInterval"/>, and show it in the system report. It costs a few clock reads and counters per callback and
    /// allocates nothing there.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>How often the summary line is logged.</summary>
    public TimeSpan ReportInterval { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>A callback that arrives later than this many buffer lengths (periods) after the previous one counts as late. The default is
    /// the whole buffered headroom, <see cref="AudioOutputOptions.Periods"/> periods of one period each: a smaller gap is absorbed by the device
    /// buffer and is not heard.</summary>
    public double LateGapBufferMultiple { get; set; } = 3.0;

    /// <summary>Width of one histogram bucket, in milliseconds. Percentiles are only as fine as this.</summary>
    public double BucketWidthMs { get; set; } = 0.25;

    /// <summary>Buckets for how long a callback takes: 200 at the default width cover up to 50 ms; anything slower lands in one more
    /// bucket past them. The deadline is about 20 ms.</summary>
    public int CallbackBucketCount { get; set; } = 200;

    /// <summary>Buckets for the gap between one callback's start and the next: 400 at the default width cover up to 100 ms.</summary>
    public int GapBucketCount { get; set; } = 400;
}
