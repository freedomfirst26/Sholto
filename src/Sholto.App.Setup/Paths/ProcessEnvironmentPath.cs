namespace Sholto.App.Setup.Paths;

/// <summary>This process's PATH (Linux: a program started now sees the same PATH, since nothing rewrites it).</summary>
public sealed class ProcessEnvironmentPath : IEnvironmentPath
{
    private const string PathVariable = "PATH";

    public string Current() => Environment.GetEnvironmentVariable(PathVariable) ?? "";
}
