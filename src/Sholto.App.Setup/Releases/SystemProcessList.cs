using System.ComponentModel;
using System.Diagnostics;

namespace Sholto.App.Setup.Releases;

/// <summary>The machine's process table, through <see cref="Process.GetProcessesByName(string)"/>.</summary>
public sealed class SystemProcessList : IProcessList
{
    public IReadOnlyList<string> PathsOf(string processName)
    {
        var paths = new List<string>();
        foreach (var process in Process.GetProcessesByName(processName))
        {
            using (process)
            {
                try
                {
                    var path = process.MainModule?.FileName;
                    if (!string.IsNullOrEmpty(path)) paths.Add(path);
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
                {
                    // Another user's process, or one that exited meanwhile: not ours to worry about.
                }
            }
        }

        return paths;
    }
}
