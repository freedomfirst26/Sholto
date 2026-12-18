namespace Sholto.Data;

/// <summary>The computer's CPU and memory headroom, averaged over a few seconds. State: published when a rounded value
/// or the level changes; a late subscriber is told the current state. Never published on a platform with no sampler.</summary>
/// <param name="Level">The worse of the CPU and memory readings.</param>
/// <param name="CpuPercent">System-wide CPU use, 0 to 100.</param>
/// <param name="MemoryUsedPercent">System memory in use (not available to programs), 0 to 100.</param>
public readonly record struct ResourcesChanged(ResourceLevel Level, int CpuPercent, int MemoryUsedPercent) : IStateEvent
{
    public int Slot => 0;
}
