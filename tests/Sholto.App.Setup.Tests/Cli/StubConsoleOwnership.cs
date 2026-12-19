using Sholto.App.Setup.Output;

namespace Sholto.App.Setup.Tests.Cli;

/// <summary>An <see cref="IConsoleOwnership"/> with a fixed answer.</summary>
public sealed class StubConsoleOwnership(bool owns) : IConsoleOwnership
{
    private readonly bool _owns = owns;

    public bool OwnsConsole() => _owns;
}
