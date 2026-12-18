using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.Audio.Dropouts;

/// <summary>Runs <c>pw-top -b</c> as a child process (it prints the whole graph once a second) and reads it on a below-normal thread.
/// A missing pw-top ends the feed; a pw-top that exits (PipeWire restarted) is started again after a pause.</summary>
public sealed class PwTopProcessFeed(IOptions<DropoutOptions> options, ILog log) : IPwTopFeed
{
    private const int CommandNotFound = 127;
    private readonly DropoutOptions _options = options.Value;
    private readonly ILog _log = log;
    private readonly object _gate = new();
    private readonly ManualResetEventSlim _stop = new();
    private Thread? _thread;
    private Process? _process;

    public void Start(Action<string> onLine)
    {
        lock (_gate)
        {
            if (_thread is not null) return;
            _thread = new Thread(() => Run(onLine)) { IsBackground = true, Name = "sholto-xrun-watch", Priority = ThreadPriority.BelowNormal };
            _thread.Start();
        }
    }

    public void Dispose()
    {
        _stop.Set();
        lock (_gate)
        {
            try { _process?.Kill(entireProcessTree: true); }
            catch (Exception) { /* already gone */ }
        }
    }

    private void Run(Action<string> onLine)
    {
        var failed = false;
        while (!_stop.IsSet)
        {
            try
            {
                // .NET ignores SIGPIPE and a child inherits that, so a pw-top whose reader died would print to nowhere forever;
                // env puts the default back, and pw-top then ends with the pipe.
                var psi = new ProcessStartInfo("env") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
                psi.ArgumentList.Add("--default-signal=PIPE");
                psi.ArgumentList.Add("pw-top");
                psi.ArgumentList.Add("-b");
                using var process = Process.Start(psi);
                if (process is null) return;
                lock (_gate) _process = process;
                process.BeginErrorReadLine();
                while (process.StandardOutput.ReadLine() is { } line) onLine(line);
                process.WaitForExit();
                if (process.ExitCode == CommandNotFound)
                {
                    _log.Info("pw-top is not installed; PipeWire xruns are not watched");
                    return;
                }
                if (!failed) _log.Warn("pw-top exited; PipeWire xruns are not being watched until it starts again");
                failed = true;
            }
            catch (Win32Exception)
            {
                _log.Info("pw-top is not installed; PipeWire xruns are not watched");
                return;
            }
            catch (Exception ex)
            {
                if (!failed) _log.Warn($"pw-top feed failed: {ex.Message}");
                failed = true;
            }
            if (_stop.Wait(_options.PipeWireRestartDelay)) break;
        }
    }
}
