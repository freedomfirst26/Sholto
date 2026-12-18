namespace Sholto.Data;

/// <summary>The NVIDIA GPU's load, read through NVML on the resources cadence. State: published when a rounded value
/// changes; a late subscriber is told the current state. Never published on a machine with no NVIDIA driver.</summary>
/// <param name="Name">The card's marketing name, e.g. "NVIDIA GeForce RTX 3070".</param>
/// <param name="UtilizationPercent">Share of the last sample period the GPU was busy, 0 to 100.</param>
/// <param name="VramUsedMb">Video memory in use, in MiB.</param>
/// <param name="VramTotalMb">Video memory installed, in MiB.</param>
/// <param name="StemsOnGpu">True when the stem worker's device probe found CUDA, so stems run on the GPU; false means the CPU.</param>
public readonly record struct GpuChanged(string Name, int UtilizationPercent, int VramUsedMb, int VramTotalMb, bool StemsOnGpu) : IStateEvent
{
    public int Slot => 0;
}
