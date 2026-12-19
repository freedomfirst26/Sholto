namespace Sholto.App.Setup.Releases;

/// <summary>Moves sholto-setup out of the folder it is about to replace (Windows cannot replace a running exe).</summary>
public interface ISelfRelauncher
{
    /// <summary>True only when the layout's app folder is replaced whole and <paramref name="processPath"/> (this
    /// program) sits under it.</summary>
    bool ShouldRelaunch(InstallLayout layout, string processPath);

    /// <summary>Copies <paramref name="processPath"/> to a new temp folder, runs the copy there with
    /// <paramref name="args"/> on this console, and returns its exit code.</summary>
    int Relaunch(string processPath, IReadOnlyList<string> args);
}
