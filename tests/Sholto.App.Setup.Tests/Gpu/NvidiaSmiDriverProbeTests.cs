using Sholto.App.Setup.Gpu;
using Sholto.App.Setup.Processes;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Gpu;

public sealed class NvidiaSmiDriverProbeTests
{
    private readonly RecordingProcessRunner _runner = new();

    private int? Probe() => new NvidiaSmiDriverProbe(_runner, new SetupOptions()).MajorVersion();

    [Fact]
    public void The_major_version_is_the_digits_before_the_first_dot()
    {
        _runner.Script("nvidia-smi", new ProcessResult(0, "580.95.05\n"));

        Assert.Equal(580, Probe());
        Assert.Equal(["nvidia-smi --query-gpu=driver_version --format=csv,noheader"], _runner.Calls);
    }

    [Fact]
    public void Only_the_first_gpu_counts()
    {
        _runner.Script("nvidia-smi", new ProcessResult(0, "575.51.03\n580.95.05\n"));

        Assert.Equal(575, Probe());
    }

    [Fact]
    public void Empty_output_is_no_driver()
    {
        _runner.Script("nvidia-smi", new ProcessResult(0, ""));

        Assert.Null(Probe());
    }

    [Fact]
    public void A_failed_run_is_no_driver()
    {
        _runner.Script("nvidia-smi", new ProcessResult(9, "NVIDIA-SMI has failed because it couldn't communicate with the NVIDIA driver."));

        Assert.Null(Probe());
    }

    [Fact]
    public void A_timed_out_run_is_no_driver()
    {
        _runner.Script("nvidia-smi", new ProcessResult(null, "580.95.05\n"));

        Assert.Null(Probe());
    }

    [Fact]
    public void Not_startable_is_no_driver()
    {
        _runner.Missing("nvidia-smi");

        Assert.Null(Probe());
    }

    [Fact]
    public void Anything_but_digits_is_no_driver()
    {
        _runner.Script("nvidia-smi", new ProcessResult(0, "[N/A]\n"));

        Assert.Null(Probe());
    }
}
