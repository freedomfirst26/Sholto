namespace Sholto.App.Audio.Dropouts;

/// <summary>For platforms without PipeWire: watches nothing.</summary>
public sealed class NoPipeWireXrunMonitor : IPipeWireXrunMonitor
{
    public void Start()
    {
    }

    public void Dispose()
    {
    }
}
