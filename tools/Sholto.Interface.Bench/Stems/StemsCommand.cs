using System.Diagnostics;

namespace Sholto.Interface.Bench.Stems;

/// <summary>Runs <c>sholto-stems</c> (found beside the bench, or named by SHOLTO_STEMS) with <c>--timings</c> and prints what it reports.</summary>
public sealed class StemsCommand : IStemsCommand
{
    public int Run(string[] args)
    {
        if (args.Length == 0) throw new ArgumentException("usage: stems <file> [--shift-offset N] [-d cpu|cuda|auto] [--threads N]");
        var worker = Environment.GetEnvironmentVariable("SHOLTO_STEMS")
            ?? Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "sholto-stems.exe" : "sholto-stems");
        var scratch = Path.Combine(Path.GetTempPath(), $"sholto_bench_stems_{Guid.NewGuid():N}");
        var psi = new ProcessStartInfo(worker) { UseShellExecute = false };
        foreach (var a in new[] { "--timings", "--out", scratch, "--filename", "{stem}.{ext}" }) psi.ArgumentList.Add(a);
        foreach (var a in args) psi.ArgumentList.Add(a);
        try
        {
            using var process = Process.Start(psi) ?? throw new InvalidOperationException($"could not start {worker}");
            process.WaitForExit();
            return process.ExitCode;
        }
        finally
        {
            if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
        }
    }
}
