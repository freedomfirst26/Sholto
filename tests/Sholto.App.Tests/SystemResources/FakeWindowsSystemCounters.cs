using Sholto.App.SystemResources;

namespace Sholto.App.Tests.SystemResources;

/// <summary>Fake kernel32 counters: CPU readings come off a queue (a queued null is a failed read), memory is one fixed
/// reading (null is a failed read).</summary>
internal sealed class FakeWindowsSystemCounters : IWindowsSystemCounters
{
    private readonly Queue<CpuTimes?> _cpu = new();

    public PhysicalMemory? Memory { get; set; } = new(16UL << 30, 4UL << 30);

    public FakeWindowsSystemCounters Then(CpuTimes? cpu)
    {
        _cpu.Enqueue(cpu);
        return this;
    }

    public CpuTimes? ReadCpuTimes() => _cpu.Dequeue();

    public PhysicalMemory? ReadPhysicalMemory() => Memory;
}
