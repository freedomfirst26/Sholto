namespace Sholto.App.SystemResources;

/// <summary>The few NVML calls the GPU source needs, over the NVIDIA management library. Every call reports failure as
/// false rather than throwing.</summary>
public interface INvmlLibrary
{
    /// <summary>Load the library and initialise NVML. False when the driver is not installed or NVML fails to start.</summary>
    bool TryInitialize();

    /// <summary>The handle of GPU number <paramref name="index"/>.</summary>
    bool TryGetDevice(uint index, out nint device);

    /// <summary>The card's name.</summary>
    bool TryGetName(nint device, out string name);

    /// <summary>GPU busy time over NVML's last sample period, 0 to 100.</summary>
    bool TryGetUtilization(nint device, out uint gpuPercent);

    /// <summary>Video memory, in bytes.</summary>
    bool TryGetMemory(nint device, out ulong totalBytes, out ulong usedBytes);
}
