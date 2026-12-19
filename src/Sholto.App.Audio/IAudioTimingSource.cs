namespace Sholto.App.Audio;

/// <summary>Reads the audio callback timing on demand, from any thread.</summary>
public interface IAudioTimingSource
{
    /// <summary>The timing so far, or null when no output device is open or timing is off.</summary>
    AudioTimingSummary? Read();
}
