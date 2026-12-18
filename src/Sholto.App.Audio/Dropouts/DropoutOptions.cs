namespace Sholto.App.Audio.Dropouts;

/// <summary>How audio dropouts are detected and counted, supplied via <c>IOptions&lt;DropoutOptions&gt;</c>.</summary>
public sealed class DropoutOptions
{
    /// <summary>Reports within this long of the last published dropout are the same tear seen by another source (or the same
    /// storm) and are folded into it, so one rip is one dropout however many sources noticed it.</summary>
    public TimeSpan MergeWindow { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>How often the router's late-callback counter is read (a background timer, never the audio thread).</summary>
    public TimeSpan LateCallbackPollInterval { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>Read PipeWire's xrun counters by running <c>pw-top -b</c> (Linux with PipeWire only; absent tools are skipped).</summary>
    public bool WatchPipeWire { get; set; } = true;

    /// <summary>pw-top prints once a second, so an xrun it reports happened in roughly the second before; the waveform tick is
    /// placed this far back from the playhead.</summary>
    public TimeSpan PipeWireLookback { get; set; } = TimeSpan.FromMilliseconds(500);

    /// <summary>How long to wait before starting pw-top again after it exits.</summary>
    public TimeSpan PipeWireRestartDelay { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>How often to look for Sholto's own PipeWire stream (it does not exist until the output device is open).</summary>
    public TimeSpan OwnStreamSearchInterval { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>Also show a dropout for an xrun on Sholto's own stream (pipewire-pulse) when the device itself had none in that block. Off:
    /// stream-side xruns are mostly absorbed by pipewire-pulse's buffering and are not heard, so they are only logged with their counts.</summary>
    public bool ShowStreamXruns { get; set; } = false;

    /// <summary>Device-side (driver or target sink) xruns needed within one pw-top block to show a dropout.</summary>
    public int MinDeviceXrunsPerBlock { get; set; } = 1;

    /// <summary>The late-callback lookback: the poll interval of the counter, since a late callback is counted when it arrives.</summary>
    public TimeSpan LateCallbackLookback { get; set; } = TimeSpan.FromMilliseconds(250);
}
