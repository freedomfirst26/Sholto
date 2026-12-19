namespace Sholto.App.SystemResources;

/// <summary>Windows sampler: CPU from <c>GetSystemTimes</c> (busy time over total time since the previous call, where
/// kernel time already includes idle time), memory from <c>GlobalMemoryStatusEx</c> (physical memory not available over
/// installed memory). The first call only primes the CPU delta. A failed read, no elapsed time, or counters that go
/// backwards is no reading; in the last two cases the new counters become the baseline.</summary>
public sealed class WindowsResourceSampler(IWindowsSystemCounters counters) : IResourceSampler
{
    private readonly IWindowsSystemCounters _counters = counters;
    private CpuTimes _last;
    private bool _primed;

    public ResourceSample? Sample()
    {
        if (_counters.ReadCpuTimes() is not { } now) return null;
        var cpu = _primed ? CpuPercentSince(_last, now) : null;
        _last = now;
        _primed = true;
        if (cpu is not { } c || MemoryUsedPercent() is not { } mem) return null;
        return new ResourceSample(c, mem);
    }

    private double? CpuPercentSince(CpuTimes last, CpuTimes now)
    {
        if (now.Idle < last.Idle || now.Kernel < last.Kernel || now.User < last.User) return null;
        double total = (double)(now.Kernel - last.Kernel) + (now.User - last.User);
        if (total <= 0) return null;
        double idle = now.Idle - last.Idle;
        return Math.Clamp(100.0 * (1.0 - idle / total), 0, 100);
    }

    private double? MemoryUsedPercent()
    {
        if (_counters.ReadPhysicalMemory() is not { Total: > 0 } memory) return null;
        return Math.Clamp(100.0 * (1.0 - (double)memory.Available / memory.Total), 0, 100);
    }
}
