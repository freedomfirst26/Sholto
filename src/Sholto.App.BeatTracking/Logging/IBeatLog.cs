namespace Sholto.App.BeatTracking.Logging;

/// <summary>Where the beat tracker reports a one-line notice, such as the GPU being unusable.</summary>
public interface IBeatLog
{
    void Info(string message);
}
