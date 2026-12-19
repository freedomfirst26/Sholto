using Sholto.App.ExternalTools;
using Sholto.App.GpuPack;
using Sholto.App.Setup;
using Sholto.App.Setup.Output;
using Sholto.App.Setup.Processes;
using Sholto.App.Setup.Releases;

namespace Sholto.Setup.Cli;

/// <summary>
/// The composition root of sholto-setup: the real console, folders and environment of this machine. The OS-specific
/// flow leaves are picked by <see cref="SetupFlowFactory"/>; this class picks only the two OS facts the command line
/// itself needs (the install layout and whether a double-clicked console must wait for Enter).
/// </summary>
public sealed class SetupCliFactory : ISetupCliFactory
{
    private const string SholtoDirVariable = "SHOLTO_DIR";
    private const string CiVariable = "CI";

    public ISetupCli Create()
    {
        var windows = OperatingSystem.IsWindows();
        var options = new SetupOptions();
        var layouts = new InstallLayoutFactory(options, windows,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify));
        var output = Console.Out;
        var input = Console.In;
        var interactive = !Console.IsInputRedirected && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CiVariable));
        var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        IConsoleOwnership ownership = OperatingSystem.IsWindows() ? new WindowsConsoleOwnership() : new NullConsoleOwnership();

        return new SetupCli(
            new SetupArgumentsFactory(windows ? GpuPackOs.Windows : GpuPackOs.Linux),
            new SetupFlowFactory(options, http, layouts, output, input, interactive),
            layouts,
            new SelfRelauncher(new ProcessRunner()),
            ownership,
            output,
            input,
            AppContext.BaseDirectory,
            Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, ExecutableName(windows)),
            Environment.GetEnvironmentVariable(SholtoDirVariable));
    }

    private string ExecutableName(bool windows) =>
        ExternalToolNames.Setup + (windows ? ".exe" : "");
}
