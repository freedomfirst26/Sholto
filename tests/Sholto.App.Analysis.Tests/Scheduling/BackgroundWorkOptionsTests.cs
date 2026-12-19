using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Analysis.Tests.Scheduling;

public class BackgroundWorkOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var options = new BackgroundWorkOptions();
        Assert.True(options.Enabled);
        Assert.Equal(3, options.Threads);
        Assert.Equal(4, options.ThreadsPerTool);
        Assert.True(options.PauseBatchWhilePlaying);
        Assert.True(options.UseSystemdScope);
        Assert.Equal(1, options.CpuWeight);
        Assert.Equal(1, options.IoWeight);
        Assert.Equal(1, options.JobCpuWeight);
        Assert.Equal(1, options.PausedJobCpuRate);
    }
}
