using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Sholto.App.Setup.Processes;

/// <summary>The real <see cref="IProcessRunner"/>, over <see cref="Process"/> with <c>UseShellExecute = false</c>.
/// <see cref="RunInteractive"/> redirects nothing, so sudo and winget can prompt on this console;
/// <see cref="Capture"/> collects standard output and standard error together.</summary>
public sealed class ProcessRunner : IProcessRunner
{
    public int? RunInteractive(string fileName, IReadOnlyList<string> arguments)
    {
        using var process = Start(Info(fileName, arguments, redirect: false));
        if (process is null) return null;
        process.WaitForExit();
        return process.ExitCode;
    }

    public ProcessResult? Capture(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout)
    {
        var output = new StringBuilder();
        var info = Info(fileName, arguments, redirect: true);
        using var process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, e) => Append(output, e.Data);
        process.ErrorDataReceived += (_, e) => Append(output, e.Data);

        if (!TryStart(process)) return null;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (!process.WaitForExit(timeout))
        {
            Kill(process);
            return new ProcessResult(null, Text(output));
        }

        process.WaitForExit(); // drains the asynchronous readers
        return new ProcessResult(process.ExitCode, Text(output));
    }

    private ProcessStartInfo Info(string fileName, IReadOnlyList<string> arguments, bool redirect)
    {
        var info = new ProcessStartInfo(fileName)
        {
            UseShellExecute = false,
            RedirectStandardOutput = redirect,
            RedirectStandardError = redirect,
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        return info;
    }

    private Process? Start(ProcessStartInfo info)
    {
        var process = new Process { StartInfo = info };
        if (TryStart(process)) return process;
        process.Dispose();
        return null;
    }

    private bool TryStart(Process process)
    {
        try
        {
            return process.Start();
        }
        catch (Win32Exception)
        {
            return false; // not found, or not executable
        }
    }

    private void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
        }
        catch (InvalidOperationException)
        {
            // It exited between the timeout and the kill.
        }
    }

    private void Append(StringBuilder output, string? line)
    {
        if (line is null) return;
        lock (output) output.Append(line).Append('\n');
    }

    private string Text(StringBuilder output)
    {
        lock (output) return output.ToString();
    }
}
