namespace Sholto.App.Audio;

/// <summary>Logs the audio callback timing summary on a timer while an output device is open.</summary>
public interface IAudioTimingReporter
{
    /// <summary>Starts reporting what <paramref name="source"/> returns (null means timing is off).</summary>
    void Start(Func<AudioTimingSummary?> source);

    /// <summary>Logs one last line and stops.</summary>
    void Stop();
}
