namespace Sholto.App.SystemResources;

/// <summary>The raw Windows system counters behind <see cref="WindowsResourceSampler"/>. A thin seam over kernel32 so the
/// sampler's arithmetic is tested on any OS.</summary>
public interface IWindowsSystemCounters
{
    /// <summary>The CPU time counters, or null when they cannot be read.</summary>
    CpuTimes? ReadCpuTimes();

    /// <summary>The physical memory totals, or null when they cannot be read.</summary>
    PhysicalMemory? ReadPhysicalMemory();
}
