using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.Versioning;

using Sholto.App.Analysis.Stems;
using Sholto.Data;
using Sholto.TestSupport.Logging;
using Sholto.TestSupport.Platform;

namespace Sholto.App.ExternalTools.Tests;

public sealed class WorkerProbingStemDeviceLogTests : IDisposable
{
    private const string Reason =
        "The probe failure is forced with a worker script that lacks the Unix execute bit; Windows has no such bit.";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"sholto_probe_log_{Guid.NewGuid():N}");

    [LinuxOnlyFact(Reason)]
    [SupportedOSPlatform("linux")]
    public async Task A_failed_probe_logs_its_reason_at_error_under_the_stems_tag()
    {
        Directory.CreateDirectory(_dir);
        var worker = Path.Combine(_dir, "sholto-stems");
        File.WriteAllText(worker, "#!/bin/sh\necho cuda\n");
        File.SetUnixFileMode(worker, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var logs = new RecordingLogFactory();
        var device = new WorkerProbingStemDevice(worker, TimeSpan.FromSeconds(10), logs);

        Assert.Equal(StemDevice.Cpu, await device.ResolveAsync());

        var line = Assert.Single(logs.Lines);
        Assert.Equal(new LoggedLine("Stems", LogLevel.Error, $"CUDA probe failed, using CPU: {StartFailureOf(worker)}"), line);
    }

    /// <summary>The message <see cref="Process.Start(ProcessStartInfo)"/> fails with for this worker.</summary>
    private string StartFailureOf(string worker)
    {
        var ex = Assert.Throws<Win32Exception>(() =>
            Process.Start(new ProcessStartInfo(worker) { UseShellExecute = false })?.Dispose());
        return ex.Message;
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }
}
