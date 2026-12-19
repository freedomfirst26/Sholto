using Sholto.App.Setup.Processes;

namespace Sholto.App.Setup.Releases;

/// <summary>Re-runs sholto-setup from <c>&lt;temp&gt;/sholto-setup-&lt;guid&gt;/</c> when it would otherwise replace
/// its own folder. sholto-setup is a single-file exe, so the exe alone is a complete copy.</summary>
public sealed class SelfRelauncher(IProcessRunner runner) : ISelfRelauncher
{
    private const string TempFolderPrefix = "sholto-setup-";

    private readonly IProcessRunner _runner = runner;

    public bool ShouldRelaunch(InstallLayout layout, string processPath)
    {
        if (!layout.ReplaceWholeAppDir) return false;

        // Only a Windows layout is replaced whole, so the paths compare without case.
        var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(layout.AppDir)) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(processPath).StartsWith(folder, StringComparison.OrdinalIgnoreCase);
    }

    public int Relaunch(string processPath, IReadOnlyList<string> args)
    {
        var folder = Path.Combine(Path.GetTempPath(), TempFolderPrefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var copy = Path.Combine(folder, Path.GetFileName(processPath));
            File.Copy(processPath, copy);
            return _runner.RunInteractive(copy, args) ?? SetupExitCodes.Failed;
        }
        finally
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The copy may still be closing; the temp folder is cleaned eventually.
            }
        }
    }
}
