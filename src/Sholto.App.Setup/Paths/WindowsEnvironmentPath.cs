using System.Runtime.Versioning;
using System.Security;

namespace Sholto.App.Setup.Paths;

/// <summary>The PATH a program started now would see on Windows: the Machine PATH, then the User PATH, both read from
/// the registry and expanded (install-deps.ps1's <c>Update-SholtoSessionPath</c>). This process's own PATH is not used:
/// it was fixed when the process started, before winget added anything.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsEnvironmentPath : IEnvironmentPath
{
    private const string PathVariable = "Path";

    public string Current() =>
        string.Join(';', new[] { Read(EnvironmentVariableTarget.Machine), Read(EnvironmentVariableTarget.User) }
            .Where(part => !string.IsNullOrEmpty(part)));

    private string? Read(EnvironmentVariableTarget target)
    {
        try
        {
            return Environment.GetEnvironmentVariable(PathVariable, target);
        }
        catch (SecurityException)
        {
            return null;
        }
    }
}
