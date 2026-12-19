namespace Sholto.Setup.Cli;

/// <summary>The composition root of sholto-setup.</summary>
public interface ISetupCliFactory
{
    /// <summary>The command line wired to this machine: its console, its folders, the network. Touches nothing yet.</summary>
    ISetupCli Create();
}
