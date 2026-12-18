using Sholto.App.SystemResources;

namespace Sholto.App.Tests.SystemResources;

/// <summary>A fake NVML: one card, or none when <see cref="Installed"/> is false.</summary>
internal sealed class FakeNvmlLibrary : INvmlLibrary
{
    public bool Installed { get; set; } = true;
    public uint Gpu { get; set; } = 37;
    public int InitCalls { get; private set; }

    public bool TryInitialize() { InitCalls++; return Installed; }
    public bool TryGetDevice(uint index, out nint device) { device = 1; return index == 0; }
    public bool TryGetName(nint device, out string name) { name = "NVIDIA GeForce RTX 3070"; return true; }
    public bool TryGetUtilization(nint device, out uint gpuPercent) { gpuPercent = Gpu; return true; }
    public bool TryGetMemory(nint device, out ulong totalBytes, out ulong usedBytes)
    {
        totalBytes = 8192UL * 1024 * 1024;
        usedBytes = 1500UL * 1024 * 1024;
        return true;
    }
}
