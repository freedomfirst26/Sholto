namespace Sholto.App.Audio.Dropouts;

/// <summary>Counts PipeWire's xruns (missed cycles) on Sholto's stream and the device it plays to, and reports each as a dropout.</summary>
public interface IPipeWireXrunMonitor : IDisposable
{
    /// <summary>Begin watching on a background thread. Call once.</summary>
    void Start();
}
