using Sholto.App.Setup.Processes;

namespace Sholto.App.Setup.Gpu;

/// <summary>Reads the driver version from <c>nvidia-smi</c>, as the old scripts did: the first line of
/// <c>--query-gpu=driver_version --format=csv,noheader</c>, the digits before the first dot. No nvidia-smi, a failed
/// or timed-out run, or anything but digits there means no driver.</summary>
public sealed class NvidiaSmiDriverProbe(IProcessRunner runner, SetupOptions options) : IGpuDriverProbe
{
    private const string Program = "nvidia-smi";

    private readonly IProcessRunner _runner = runner;
    private readonly TimeSpan _timeout = options.DriverProbeTimeout;

    public int? MajorVersion()
    {
        var result = _runner.Capture(Program, ["--query-gpu=driver_version", "--format=csv,noheader"], _timeout);
        if (result is not { ExitCode: 0 }) return null;

        var line = result.Output.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);
        if (line is null) return null;

        var dot = line.IndexOf('.');
        var major = dot < 0 ? line : line[..dot];
        return major.Length > 0 && major.All(char.IsAsciiDigit) && int.TryParse(major, out var version) ? version : null;
    }
}
