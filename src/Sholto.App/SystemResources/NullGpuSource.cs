namespace Sholto.App.SystemResources;

/// <summary>No GPU to read (no NVML on this platform): never reports, so the report's GPU row stays hidden.</summary>
public sealed class NullGpuSource : IGpuSource
{
    public bool TryRead(out GpuReading reading)
    {
        reading = default;
        return false;
    }
}
