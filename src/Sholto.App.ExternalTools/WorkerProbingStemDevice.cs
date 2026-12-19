using System.Diagnostics;

using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.Data;

namespace Sholto.App.ExternalTools;

/// <summary>
/// Asks the stem worker once whether it will find CUDA (<c>sholto-stems --probe-device</c> prints <c>cuda</c> or <c>cpu</c>),
/// and caches the answer for the life of the process. Anything short of a clean "cuda" — no worker, a crash, a timeout —
/// is <see cref="StemDevice.Cpu"/>, so a machine without CUDA keeps the serial order.
/// The probe runs on the thread pool at idle priority like every other analysis child; it is not tied to any caller's
/// cancellation, because its answer is shared by every later caller.
/// </summary>
public sealed class WorkerProbingStemDevice : IStemDevice
{
    private readonly Lazy<Task<StemDevice>> _device;
    private readonly ILog _log;

    private readonly IBackgroundCommandFactory _commands;
    private readonly IProcessConfiner _confiner;

    public WorkerProbingStemDevice(
        string workerBinaryPath,
        TimeSpan timeout,
        ILogFactory logs,
        IBackgroundCommandFactory? commands = null,
        IProcessConfiner? confiner = null)
    {
        _commands = commands ?? new DirectCommandFactory();
        _confiner = confiner ?? new NoProcessConfiner();
        _log = logs.Create("Stems");
        _device = new Lazy<Task<StemDevice>>(
            () => Task.Run(() => Probe(workerBinaryPath, timeout)), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public Task<StemDevice> ResolveAsync(CancellationToken ct = default) => _device.Value.WaitAsync(ct);

    private StemDevice Probe(string workerBinaryPath, TimeSpan timeout)
    {
        try
        {
            var psi = _commands.Create(workerBinaryPath, ["--probe-device"]);
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.UseShellExecute = false;

            using var process = Process.Start(psi);
            if (process is null) return StemDevice.Cpu;
            using var confinement = _confiner.Confine(process);
            var stdout = process.StandardOutput.ReadToEndAsync();
            process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(timeout))
            {
                process.Kill(entireProcessTree: true);
                return StemDevice.Cpu;
            }
            return process.ExitCode == 0 && stdout.GetAwaiter().GetResult().Trim() == "cuda"
                ? StemDevice.Cuda
                : StemDevice.Cpu;
        }
        catch (Exception ex)
        {
            _log.Error($"CUDA probe failed, using CPU: {ex.Message}");
            return StemDevice.Cpu;
        }
    }
}
