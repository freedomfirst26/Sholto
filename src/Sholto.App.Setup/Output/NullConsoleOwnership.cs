namespace Sholto.App.Setup.Output;

/// <summary>The console ownership on Linux: a terminal always outlives sholto-setup, so it never needs to wait.</summary>
public sealed class NullConsoleOwnership : IConsoleOwnership
{
    public bool OwnsConsole() => false;
}
