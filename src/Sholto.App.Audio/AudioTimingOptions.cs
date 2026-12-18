namespace Sholto.App.Audio;

/// <summary>Audio-callback diagnostics, supplied via the standard <c>IOptions&lt;AudioTimingOptions&gt;</c>
/// pipeline. The Host turns <see cref="Enabled"/> off with <c>SHOLTO_AUDIO_TIMING=0</c> (<c>AudioTimingOptionsFactory</c>).</summary>
public sealed class AudioTimingOptions
{
    /// <summary>Record how long each output-router callback takes and how late each one arrives, and log a summary every
    /// <see cref="ReportInterval"/>. It costs one clock read and a few counters per callback and allocates nothing there.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>How often the summary line is logged.</summary>
    public TimeSpan ReportInterval { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>A callback that arrives later than this many buffer lengths (periods) after the previous one counts as late. The default is
    /// the whole buffered headroom, <see cref="AudioOutputOptions.Periods"/> periods of one period each: a smaller gap is absorbed by the device
    /// buffer and is not heard.</summary>
    public double LateGapBufferMultiple { get; set; } = 3.0;
}
