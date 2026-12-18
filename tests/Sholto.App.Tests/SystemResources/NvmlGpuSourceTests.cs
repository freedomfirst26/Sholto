using Sholto.App.SystemResources;

namespace Sholto.App.Tests.SystemResources;

public class NvmlGpuSourceTests
{
    [Fact]
    public void Reads_name_utilisation_and_memory_in_mib()
    {
        var source = new NvmlGpuSource(new FakeNvmlLibrary());
        Assert.True(source.TryRead(out var r));
        Assert.Equal(new GpuReading("NVIDIA GeForce RTX 3070", 37, 1500, 8192), r);
    }

    [Fact]
    public void No_driver_never_reports_and_initialises_only_once()
    {
        var nvml = new FakeNvmlLibrary { Installed = false };
        var source = new NvmlGpuSource(nvml);
        Assert.False(source.TryRead(out _));
        Assert.False(source.TryRead(out _));
        Assert.Equal(1, nvml.InitCalls);
    }
}
