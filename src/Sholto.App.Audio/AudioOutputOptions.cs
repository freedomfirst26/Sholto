using SoundFlow.Backends.MiniAudio.Enums;

namespace Sholto.App.Audio;

/// <summary>The buffer the output device is asked for, supplied via <c>IOptions&lt;AudioOutputOptions&gt;</c>. The Host can override
/// the period with <c>SHOLTO_AUDIO_PERIOD_MS</c>.
///
/// <para>On PipeWire (through pipewire-pulse) the server runs the whole graph at about <c>period / 4</c>, rounded down to a power
/// of two frames: 20 ms gives a 128-frame (2.7 ms) cycle, 22 to 42 ms gives 256 (5.3 ms), 43 ms or more gives 512 (10.7 ms).
/// A larger period means more slack per cycle and more output latency (jog, scratch and cue feel).</para></summary>
public sealed class AudioOutputOptions
{
    /// <summary>Length of one device period in milliseconds.</summary>
    public int PeriodMs { get; set; } = 20;

    /// <summary>How many periods the device buffers.</summary>
    public int Periods { get; set; } = 3;

    /// <summary>How the playback device is opened. Exclusive asks the driver for miniaudio's own channel layout, so a
    /// 4-channel controller is not remixed by Windows; a refused exclusive open falls back to shared. The Host sets it
    /// from <c>SHOLTO_AUDIO_SHARE_MODE</c>, read on Windows only.</summary>
    public ShareMode ShareMode { get; set; } = ShareMode.Shared;
}
