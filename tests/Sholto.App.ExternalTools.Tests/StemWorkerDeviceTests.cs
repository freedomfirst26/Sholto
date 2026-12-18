using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.ToolBoundary;
using Sholto.TestSupport.Platform;

namespace Sholto.App.ExternalTools.Tests;

public class StemWorkerDeviceTests
{
    private const string ProbeRigReason =
        "ProbeRig fakes the stem worker as a #! shell script and marks it executable with SetUnixFileMode; neither exists on Windows.";

    [Theory]
    [InlineData(StemDevice.Cuda, "cuda")]
    [InlineData(StemDevice.Cpu, "cpu")]
    public async Task The_worker_is_always_told_its_device_explicitly(StemDevice device, string expected)
    {
        var tool = new ArgsRecordingTool();
        var step = new ToolStemAnalysisStep(tool, _ => "/work", new FixedStemDevice(device), new ToolOutcomeFactory());

        await Assert.ThrowsAsync<InvalidOperationException>(() => step.AnalyzeAsync("/music/a.mp3", new NullAnalysisReporter()));

        var args = tool.Args!;
        var at = args.ToList().IndexOf("-d");
        Assert.True(at >= 0, "no -d flag was passed");
        Assert.Equal(expected, args[at + 1]);
    }

    [LinuxOnlyFact(ProbeRigReason)]
    public async Task Probe_reports_cuda_when_the_worker_says_cuda()
    {
        using var rig = new ProbeRig("cuda");

        Assert.Equal(StemDevice.Cuda, await rig.Device.ResolveAsync());
    }

    [LinuxOnlyFact(ProbeRigReason)]
    public async Task Probe_reports_cpu_when_the_worker_says_cpu()
    {
        using var rig = new ProbeRig("cpu");

        Assert.Equal(StemDevice.Cpu, await rig.Device.ResolveAsync());
    }

    [Fact]
    public async Task Probe_reports_cpu_when_the_worker_cannot_be_found()
    {
        var device = new WorkerProbingStemDevice("/no/such/sholto-stems", TimeSpan.FromSeconds(5), new RecordingLogFactory());

        Assert.Equal(StemDevice.Cpu, await device.ResolveAsync());
    }

    [LinuxOnlyFact(ProbeRigReason)]
    public async Task Probe_runs_once_however_many_callers_ask()
    {
        using var rig = new ProbeRig("cuda");

        await Task.WhenAll(rig.Device.ResolveAsync(), rig.Device.ResolveAsync(), rig.Device.ResolveAsync());
        await rig.Device.ResolveAsync();

        Assert.Equal(1, rig.Runs);
    }

    private sealed class ArgsRecordingTool : IExternalTool
    {
        public IReadOnlyList<string>? Args { get; private set; }
        public bool IsAvailable => true;

        public Task<ToolOutcome<T>> RunAsync<T>(
            IToolDefinition<T> tool, ToolInput toolInput, IAnalysisReporter reporter, CancellationToken ct)
        {
            Args = tool.BuildArgs(toolInput);
            return Task.FromResult(tool.Verify(toolInput, "", exitCode: 1));
        }
    }
}
