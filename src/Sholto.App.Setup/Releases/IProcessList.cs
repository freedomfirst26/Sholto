namespace Sholto.App.Setup.Releases;

/// <summary>The programs running now.</summary>
public interface IProcessList
{
    /// <summary>The executable path of every running process named <paramref name="processName"/> (no extension),
    /// skipping those whose path this user may not read.</summary>
    IReadOnlyList<string> PathsOf(string processName);
}
