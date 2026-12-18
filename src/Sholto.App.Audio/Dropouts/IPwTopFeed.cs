namespace Sholto.App.Audio.Dropouts;

/// <summary>The lines of a long-running <c>pw-top -b</c>, delivered on a background thread.</summary>
public interface IPwTopFeed : IDisposable
{
    /// <summary>Starts the process and calls <paramref name="onLine"/> for each line it prints, on the feed's own thread.</summary>
    void Start(Action<string> onLine);
}
