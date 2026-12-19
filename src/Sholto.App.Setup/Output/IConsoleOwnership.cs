namespace Sholto.App.Setup.Output;

/// <summary>Whether sholto-setup has its console to itself, which on Windows means it was double-clicked: the window
/// closes when it exits, so it must wait ("Press Enter to close") before its last lines vanish.</summary>
public interface IConsoleOwnership
{
    /// <summary>True when no other program (a shell) shares this console.</summary>
    bool OwnsConsole();
}
