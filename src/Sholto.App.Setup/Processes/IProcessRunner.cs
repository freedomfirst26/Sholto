namespace Sholto.App.Setup.Processes;

/// <summary>Starts other programs (apt, winget, sudo, the app's self-test).</summary>
public interface IProcessRunner
{
    /// <summary>Runs <paramref name="fileName"/> attached to this console, so it can prompt. Returns its exit code,
    /// or null when it could not be started.</summary>
    int? RunInteractive(string fileName, IReadOnlyList<string> arguments);

    /// <summary>Runs <paramref name="fileName"/> and captures its output, killing it after <paramref name="timeout"/>.
    /// Returns null when it could not be started.</summary>
    ProcessResult? Capture(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout);
}
