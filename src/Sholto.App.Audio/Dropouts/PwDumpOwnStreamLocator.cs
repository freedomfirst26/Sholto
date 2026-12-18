using System.Diagnostics;

namespace Sholto.App.Audio.Dropouts;

/// <summary>Locates the stream by listing the graph with <c>pw-dump</c> and looking for this process's playback node.</summary>
public sealed class PwDumpOwnStreamLocator(IOwnStreamFactory streams, int processId) : IOwnStreamLocator
{
    private readonly IOwnStreamFactory _streams = streams;
    private readonly int _processId = processId;
    private readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    public OwnStream? Locate()
    {
        try
        {
            var psi = new ProcessStartInfo("pw-dump") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            using var process = Process.Start(psi);
            if (process is null) return null;
            var output = process.StandardOutput.ReadToEndAsync();
            _ = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(_timeout))
            {
                process.Kill(entireProcessTree: true);
                return null;
            }
            return process.ExitCode == 0 ? _streams.Create(output.GetAwaiter().GetResult(), _processId) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
