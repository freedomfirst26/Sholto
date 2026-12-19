namespace Sholto.Setup.Cli;

/// <summary>sholto-setup's command line, run once.</summary>
public interface ISetupCli
{
    /// <summary>Runs the command <paramref name="args"/> name and returns the exit code: 0 ok, 1 a required step
    /// failed, 2 usage.</summary>
    Task<int> RunAsync(string[] args, CancellationToken ct);
}
