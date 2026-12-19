namespace Sholto.Setup.Cli;

/// <summary>The command line could not be read. <see cref="Exception.Message"/> is a one-line reason for the user,
/// printed above the usage text; the program then exits with <see cref="App.Setup.SetupExitCodes.Usage"/>.</summary>
public sealed class SetupUsageException(string reason) : Exception(reason);
