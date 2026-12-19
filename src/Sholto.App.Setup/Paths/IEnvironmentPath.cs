namespace Sholto.App.Setup.Paths;

/// <summary>The PATH a program started now would see (on Windows, re-read from the registry, so a tool installed a
/// moment ago is included).</summary>
public interface IEnvironmentPath
{
    /// <summary>The current PATH.</summary>
    string Current();
}
