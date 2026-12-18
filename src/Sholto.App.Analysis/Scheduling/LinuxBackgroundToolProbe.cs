using System.Diagnostics;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>Looks the helpers up on the PATH and checks once that a user scope can really be started.</summary>
public sealed class LinuxBackgroundToolProbe(Func<string, string?> env) : IBackgroundToolProbe
{
    private readonly TimeSpan ScopeProbeTimeout = TimeSpan.FromSeconds(3);

    private readonly string[] _path = (env("PATH") ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries);

    public bool Has(string program) => _path.Any(dir => File.Exists(Path.Combine(dir, program)));

    public bool CanRunUserScope()
    {
        if (!Has("systemd-run")) return false;
        try
        {
            var psi = new ProcessStartInfo("systemd-run")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            foreach (var arg in new[] { "--user", "--scope", "--quiet", "true" }) psi.ArgumentList.Add(arg);
            using var process = Process.Start(psi);
            if (process is null) return false;
            process.StandardOutput.ReadToEndAsync();
            process.StandardError.ReadToEndAsync();
            if (process.WaitForExit(ScopeProbeTimeout)) return process.ExitCode == 0;
            process.Kill(entireProcessTree: true);
            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
