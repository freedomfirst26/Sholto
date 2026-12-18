namespace Sholto.App.BeatTracking.Tests;

public sealed class BeatTrackerOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var o = new BeatTrackerOptions();
        Assert.Equal("beat-this-final0.sbm", o.ModelFileName);
        Assert.Equal("a26f6d9bf7c1269062eaafc7b37515f6eae7923e09647a0c991696bdd951cf5e", o.ModelSha256);
        Assert.Equal("https://github.com/freedomfirst26/sholto/releases/download/models-v1/beat-this-final0.sbm", o.ModelUrl);
        Assert.Equal(0, o.MaxThreads);
        Assert.Equal(0, o.BatchThreads);
        Assert.Equal(1, o.MaxConcurrentRuns);
        Assert.Equal(BeatComputeDevice.Auto, o.Device);
        Assert.Equal(1_073_741_824L, o.GpuMemoryLimitBytes);
        Assert.Equal("beat-this-final0.onnx", o.GraphFileName);
    }
}
