namespace Sholto.App.SystemResources;

/// <summary>Watches the computer's CPU and memory headroom and publishes it for the top bar's resources dot.</summary>
public interface IResourceMonitor : IDisposable
{
    /// <summary>Begin sampling on a background timer. Call once.</summary>
    void Start();
}
