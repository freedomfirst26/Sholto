using System.Diagnostics;

namespace Sholto.App.Audio.Scheduling;

/// <summary>RealtimeKit over <c>busctl</c> on the system bus (no D-Bus library is needed for four calls). Never call it from the
/// audio thread: each call starts a short-lived process.</summary>
public sealed class RtkitRealtimeKit : IRealtimeKit
{
    private const string Destination = "org.freedesktop.RealtimeKit1";
    private const string ObjectPath = "/org/freedesktop/RealtimeKit1";
    private readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(5);

    public int TryMakeRealtime(int processId, int threadId, int priority)
    {
        var max = ReadProperty("MaxRealtimePriority");
        if (max is null or < 1) return 0;
        var granted = Math.Clamp(priority, 1, max.Value);
        return Busctl("call", Destination, ObjectPath, Destination, "MakeThreadRealtimeWithPID", "ttu",
            processId.ToString(), threadId.ToString(), granted.ToString()) is not null ? granted : 0;
    }

    public bool TryMakeHighPriority(int processId, int threadId, int nice, out int granted)
    {
        granted = 0;
        var min = ReadProperty("MinNiceLevel");
        if (min is null) return false;
        granted = Math.Max(nice, min.Value);
        return Busctl("call", Destination, ObjectPath, Destination, "MakeThreadHighPriorityWithPID", "tti",
            processId.ToString(), threadId.ToString(), granted.ToString()) is not null;
    }

    /// <summary>An integer property of the service, parsed from busctl's "i 20" output; null if it could not be read.</summary>
    private int? ReadProperty(string name)
    {
        var output = Busctl("get-property", Destination, ObjectPath, Destination, name);
        var last = output?.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        return int.TryParse(last, out var value) ? value : null;
    }

    /// <summary>Runs <c>busctl --system</c> with the arguments; its output on success, null on any failure.</summary>
    private string? Busctl(params string[] arguments)
    {
        try
        {
            var psi = new ProcessStartInfo("busctl")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            psi.ArgumentList.Add("--system");
            foreach (var arg in arguments) psi.ArgumentList.Add(arg);
            using var process = Process.Start(psi);
            if (process is null) return null;
            var stdout = process.StandardOutput.ReadToEndAsync();
            process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(CallTimeout))
            {
                process.Kill(entireProcessTree: true);
                return null;
            }
            return process.ExitCode == 0 ? stdout.GetAwaiter().GetResult().Trim() : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
