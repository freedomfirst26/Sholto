namespace Sholto.App.SystemResources;

/// <summary>Reads GPU 0 through NVML. Initialises on the first call; a machine with no NVIDIA driver fails once and is never
/// retried (the driver cannot appear mid-session without a restart). The name is read once, so a tick allocates nothing.</summary>
public sealed class NvmlGpuSource(INvmlLibrary nvml) : IGpuSource
{
    private const ulong Mib = 1024UL * 1024UL;

    private readonly INvmlLibrary _nvml = nvml;
    private bool _initialised;
    private bool _usable;
    private nint _device;
    private string _name = "";

    public bool TryRead(out GpuReading reading)
    {
        reading = default;
        if (!_initialised)
        {
            _initialised = true;
            _usable = _nvml.TryInitialize() && _nvml.TryGetDevice(0, out _device) && _nvml.TryGetName(_device, out _name);
        }
        if (!_usable) return false;
        if (!_nvml.TryGetUtilization(_device, out var gpu) || !_nvml.TryGetMemory(_device, out var total, out var used)) return false;
        reading = new GpuReading(_name, (int)Math.Min(gpu, 100u), (int)(used / Mib), (int)(total / Mib));
        return true;
    }
}
