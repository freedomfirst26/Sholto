namespace Sholto.App.Setup.Releases;

/// <summary>Looks for a running Sholto whose executable sits under the app folder. Paths compare without case on
/// Windows (<paramref name="windows"/>), with case elsewhere.</summary>
public sealed class RunningAppGuard(IProcessList processes, bool windows) : IRunningAppGuard
{
    private readonly IProcessList _processes = processes;
    private readonly StringComparison _comparison = windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public bool IsRunningFrom(InstallLayout layout)
    {
        var name = Path.GetFileNameWithoutExtension(layout.AppExecutable);
        var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(layout.AppDir)) + Path.DirectorySeparatorChar;
        return _processes.PathsOf(name).Any(path => Path.GetFullPath(path).StartsWith(folder, _comparison));
    }
}
