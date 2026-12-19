using Sholto.App.SystemResources;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Tests.SystemResources;

public sealed class WindowsResourceSamplerTests
{
    private readonly CpuTimes Start = new(100, 200, 100);
    private readonly CpuTimes Later = new(150, 300, 200);

    [Fact]
    public void First_sample_only_primes()
    {
        var sampler = new WindowsResourceSampler(new FakeWindowsSystemCounters().Then(Start));
        Assert.Null(sampler.Sample());
    }

    [Fact]
    public void Cpu_is_busy_over_total_with_kernel_counting_idle()
    {
        var sampler = new WindowsResourceSampler(new FakeWindowsSystemCounters().Then(Start).Then(Later));
        sampler.Sample();
        Assert.Equal(new ResourceSample(75.0, 75.0), sampler.Sample());
    }

    [Fact]
    public void No_elapsed_time_is_no_reading()
    {
        var sampler = new WindowsResourceSampler(new FakeWindowsSystemCounters().Then(Start).Then(Start));
        sampler.Sample();
        Assert.Null(sampler.Sample());
    }

    [Fact]
    public void Counters_going_backwards_is_no_reading_and_reprimes()
    {
        var sampler = new WindowsResourceSampler(new FakeWindowsSystemCounters().Then(Later).Then(Start).Then(Later));
        sampler.Sample();
        Assert.Null(sampler.Sample());
        Assert.Equal(75.0, sampler.Sample()!.Value.CpuPercent);
    }

    [Fact]
    public void A_failed_read_is_no_reading()
    {
        var cpuFails = new WindowsResourceSampler(new FakeWindowsSystemCounters().Then(Start).Then(null));
        cpuFails.Sample();
        Assert.Null(cpuFails.Sample());

        var memoryFails = new WindowsResourceSampler(new FakeWindowsSystemCounters { Memory = null }.Then(Start).Then(Later));
        memoryFails.Sample();
        Assert.Null(memoryFails.Sample());

        var noMemory = new WindowsResourceSampler(new FakeWindowsSystemCounters { Memory = new(0, 0) }.Then(Start).Then(Later));
        noMemory.Sample();
        Assert.Null(noMemory.Sample());
    }

    [WindowsOnlyFact("reads kernel32")]
    public void Real_counters_give_percentages()
    {
        var sampler = new WindowsResourceSampler(new Kernel32SystemCounters());
        sampler.Sample();
        Thread.Sleep(250);
        var sample = sampler.Sample();
        Assert.NotNull(sample);
        Assert.InRange(sample.Value.CpuPercent, 0, 100);
        Assert.InRange(sample.Value.MemoryUsedPercent, 0, 100);
    }
}
