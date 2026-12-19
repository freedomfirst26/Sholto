namespace Sholto.App.Setup.Processes;

/// <summary>How a captured process ended.</summary>
/// <param name="ExitCode">The exit code; null when the process timed out (and was killed).</param>
/// <param name="Output">Its standard output and standard error, together.</param>
public sealed record ProcessResult(int? ExitCode, string Output);
