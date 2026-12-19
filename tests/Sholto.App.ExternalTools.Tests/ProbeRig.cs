namespace Sholto.App.ExternalTools.Tests;

/// <summary>A fake stem worker, a shell script that prints <paramref name="answer"/> for <c>--probe-device</c> and counts its
/// runs, so <see cref="WorkerProbingStemDevice"/> runs for real without the model.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("linux")]
internal sealed class ProbeRig : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"sholto_probe_{Guid.NewGuid():N}");
    private readonly string _counter;

    public WorkerProbingStemDevice Device { get; }
    public int Runs => File.Exists(_counter) ? File.ReadAllLines(_counter).Length : 0;

    public ProbeRig(string answer)
    {
        Directory.CreateDirectory(_dir);
        _counter = Path.Combine(_dir, "runs");
        var worker = Path.Combine(_dir, "sholto-stems");
        File.WriteAllText(worker, $"#!/bin/sh\necho run >> '{_counter}'\necho {answer}\n");
        File.SetUnixFileMode(worker, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Device = new WorkerProbingStemDevice(worker, TimeSpan.FromSeconds(10), new RecordingLogFactory());
    }

    public void Dispose() => Directory.Delete(_dir, recursive: true);
}
