using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>Wraps a command, outermost first, as <c>systemd-run --user --scope -p CPUWeight=1 -p IOWeight=1 --</c>
/// (a minimal CPU and IO share for the whole process tree), then <c>chrt --idle 0</c> (SCHED_IDLE: runs only on spare CPU),
/// then <c>ionice -c 3</c> (idle IO class), then the tool. Each wrapper is used only if it is installed, and each one
/// replaces itself with the next by exec, so the process id the caller starts is the tool's own and killing it kills the tool.
/// Also caps the numeric libraries' thread counts. With <see cref="BackgroundWorkOptions.Enabled"/> off, the command is untouched.</summary>
public sealed class BackgroundCommandFactory(IOptions<BackgroundWorkOptions> options, IBackgroundToolProbe probe) : IBackgroundCommandFactory
{
    private readonly BackgroundWorkOptions _options = options.Value;
    private readonly IBackgroundToolProbe _probe = probe;
    private readonly Lazy<bool> _scope = new(
        () => options.Value.Enabled && options.Value.UseSystemdScope && probe.CanRunUserScope(),
        LazyThreadSafetyMode.ExecutionAndPublication);

    public ProcessStartInfo Create(string fileName, IReadOnlyList<string> arguments)
    {
        var command = new List<string>();
        if (_options.Enabled)
        {
            if (_scope.Value)
                command.AddRange(["systemd-run", "--user", "--scope", "--quiet",
                    "-p", $"CPUWeight={_options.CpuWeight}", "-p", $"IOWeight={_options.IoWeight}", "--"]);
            if (_probe.Has("chrt")) command.AddRange(["chrt", "--idle", "0"]);
            if (_probe.Has("ionice")) command.AddRange(["ionice", "-c", "3"]);
        }
        command.Add(fileName);
        command.AddRange(arguments);

        var psi = new ProcessStartInfo(command[0]);
        for (var i = 1; i < command.Count; i++) psi.ArgumentList.Add(command[i]);
        if (_options.Enabled)
        {
            var threads = Math.Max(1, _options.ThreadsPerTool).ToString();
            psi.Environment["OMP_NUM_THREADS"] = threads;
        }
        return psi;
    }
}
