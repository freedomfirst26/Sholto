using System.Runtime.Versioning;

using Sholto.App.Analysis.Stems;
using Sholto.TestSupport.Logging;
using Sholto.TestSupport.Platform;

namespace Sholto.App.ExternalTools.Tests;

public sealed class WorkerProbingStemDeviceConfineTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"sholto_probe_confine_{Guid.NewGuid():N}");

    private const string Reason =
        "The worker is faked as a #! shell script marked executable with SetUnixFileMode, as in ProbeRig; neither exists on Windows.";

    [LinuxOnlyFact(Reason)]
    [SupportedOSPlatform("linux")]
    public async Task The_probe_process_is_confined()
    {
        // Built the way ProbeRig builds the device: a shell-script worker that answers the probe.
        Directory.CreateDirectory(_dir);
        var worker = Path.Combine(_dir, "sholto-stems");
        File.WriteAllText(worker, "#!/bin/sh\necho cpu\n");
        File.SetUnixFileMode(worker, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var confiner = new RecordingProcessConfiner([]);
        var device = new WorkerProbingStemDevice(worker, TimeSpan.FromSeconds(10), new RecordingLogFactory(), confiner: confiner);

        Assert.Equal(StemDevice.Cpu, await device.ResolveAsync());

        Assert.Equal(1, confiner.Count);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }
}
