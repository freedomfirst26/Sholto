namespace Sholto.App.SystemResources;

/// <summary>Starts several monitors (CPU and memory, GPU) as one, so the root holds a single resources monitor.</summary>
public sealed class CompositeResourceMonitor(IReadOnlyList<IResourceMonitor> monitors) : IResourceMonitor
{
    private readonly IReadOnlyList<IResourceMonitor> _monitors = monitors;

    public void Start()
    {
        foreach (var monitor in _monitors) monitor.Start();
    }

    public void Dispose()
    {
        foreach (var monitor in _monitors) monitor.Dispose();
    }
}
