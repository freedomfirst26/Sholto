using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.Tests.Cli;

/// <summary>An <see cref="ISelfRelauncher"/> that says <see cref="Relaunch"/> is needed when <see cref="Inside"/> is
/// set, records the args it was asked to re-run with, and returns <see cref="Exit"/>.</summary>
public sealed class StubSelfRelauncher : ISelfRelauncher
{
    public bool Inside { get; set; }

    public int Exit { get; set; }

    public IReadOnlyList<string>? RelaunchedWith { get; private set; }

    public bool ShouldRelaunch(InstallLayout layout, string processPath) => Inside;

    public int Relaunch(string processPath, IReadOnlyList<string> args)
    {
        RelaunchedWith = args;
        return Exit;
    }
}
