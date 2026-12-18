using Sholto.StemWorker.Cli;
using Sholto.StemWorker.Inference;

namespace Sholto.StemWorker.Tests;

public sealed class CliArgumentsFactoryTests
{
    private readonly CliArgumentsFactory _factory = new();

    [Fact]
    public void Demucs_style_arguments_are_read()
    {
        var a = _factory.Create(["-d", "cuda", "--out", "/w", "--filename", "{stem}.{ext}", "/m/a.mp3"]);

        Assert.Equal(StemDevicePreference.Cuda, a.Device);
        Assert.Equal("/w", a.OutDirectory);
        Assert.Equal("{stem}.{ext}", a.FileNameTemplate);
        Assert.Equal("/m/a.mp3", a.Input);
        Assert.False(a.ProbeDevice);
    }

    [Fact]
    public void The_probe_needs_no_input_and_the_bench_switches_are_read()
    {
        Assert.True(_factory.Create(["--probe-device"]).ProbeDevice);
        var a = _factory.Create(["--out", "/w", "--shift-offset", "5", "--threads", "2", "--timings", "x.wav"]);
        Assert.Equal(5, a.ShiftOffset);
        Assert.Equal(2, a.Threads);
        Assert.True(a.Timings);
    }

    [Theory]
    [InlineData("-d", "gpu", "x.wav")]
    [InlineData("--out", "/w")]
    [InlineData("--nope", "x.wav")]
    public void Bad_command_lines_are_refused(params string[] args)
    {
        Assert.Throws<CliUsageException>(() => _factory.Create(args));
    }
}
