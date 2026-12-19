using Sholto.App.Setup;
using Sholto.App.Setup.Output;
using Sholto.App.Setup.Releases;

namespace Sholto.Setup.Cli;

/// <summary>
/// Reads the command line, then: a usage error prints its reason and the usage (exit 2); help prints the usage
/// (exit 0); <c>install</c> from inside the folder it would replace re-runs itself from a temp copy and returns that
/// copy's exit code; anything else runs on the flow. Last, when sholto-setup has its console to itself (double-clicked
/// on Windows), it waits for Enter so its last lines do not vanish with the window.
/// </summary>
/// <param name="appFolder">The folder this program sits in: <c>deps</c> and <c>verify</c> work on the Sholto beside it.</param>
/// <param name="processPath">This program's executable, copied by the relauncher.</param>
/// <param name="sholtoDir">The <c>SHOLTO_DIR</c> variable, or null.</param>
public sealed class SetupCli(
    ISetupArgumentsFactory arguments,
    ISetupFlowFactory flows,
    IInstallLayoutFactory layouts,
    ISelfRelauncher relauncher,
    IConsoleOwnership ownership,
    TextWriter output,
    TextReader input,
    string appFolder,
    string processPath,
    string? sholtoDir) : ISetupCli
{
    private const string AppName = "Sholto";
    private const string WindowsExecutableSuffix = ".exe";

    /// <summary>The usage text, as the spec's command line has it.</summary>
    public const string Usage = """
        Usage: sholto-setup [install | deps | verify | check-pins] [options]
          install     download the latest release (or --tag) into the install folder, then deps,
                      the app-menu entry and launch. Re-run to update.
          deps        install the runtime tools and the GPU pack for the Sholto beside this program.
          verify      run the checks; exit 1 if stem separation is broken.
          check-pins  download every GPU pack file for --os and check its SHA-256; installs nothing.
          (none)      deps when Sholto is beside this program, else install.
        Options:
          --dir PATH  install folder (or set SHOLTO_DIR)
          --tag TAG   install this release instead of the latest (e.g. a release candidate)
          --yes, -y   never ask; never run sudo for the real-time group
          --no-gpu    skip the optional NVIDIA GPU pack
          --no-stems  verify: broken stem separation is a note, not a failure
          --no-run    do not start Sholto when the install is done
          --os OS     check-pins: linux or windows (default: this one)
          --help, -h  this text
        Exit: 0 ok, 1 a required step failed, 2 usage.
        """;

    private readonly ISetupArgumentsFactory _arguments = arguments;
    private readonly ISetupFlowFactory _flows = flows;
    private readonly IInstallLayoutFactory _layouts = layouts;
    private readonly ISelfRelauncher _relauncher = relauncher;
    private readonly IConsoleOwnership _ownership = ownership;
    private readonly TextWriter _output = output;
    private readonly TextReader _input = input;
    private readonly string _appFolder = appFolder;
    private readonly string _processPath = processPath;
    private readonly string? _sholtoDir = sholtoDir;

    public async Task<int> RunAsync(string[] args, CancellationToken ct)
    {
        try
        {
            return await DispatchAsync(args, ct);
        }
        finally
        {
            if (_ownership.OwnsConsole())
            {
                _output.WriteLine();
                _output.WriteLine("Press Enter to close.");
                _output.Flush();
                _input.ReadLine();
            }
        }
    }

    private async Task<int> DispatchAsync(string[] args, CancellationToken ct)
    {
        SetupRequest request;
        try
        {
            request = _arguments.Create(args, BesideSholto(), _sholtoDir);
        }
        catch (SetupUsageException ex)
        {
            _output.WriteLine($"sholto-setup: {ex.Message}");
            _output.WriteLine(Usage);
            _output.Flush();
            return SetupExitCodes.Usage;
        }

        if (request.Verb == SetupVerb.Help)
        {
            _output.WriteLine(Usage);
            _output.Flush();
            return SetupExitCodes.Ok;
        }

        if (request.Verb == SetupVerb.Install && _relauncher.ShouldRelaunch(_layouts.Create(request.Dir), _processPath))
            return _relauncher.Relaunch(_processPath, args);

        var flow = _flows.Create(request);
        return request.Verb switch
        {
            SetupVerb.Install => await flow.InstallAsync(request, ct),
            SetupVerb.Deps => await flow.DepsAsync(request, ct),
            SetupVerb.Verify => await flow.VerifyAsync(request, AppDir(request), ct),
            SetupVerb.CheckPins => await flow.CheckPinsAsync(request.PinsOs!.Value, ct),
            _ => SetupExitCodes.Usage,
        };
    }

    /// <summary>The Sholto to verify: the one in <c>--dir</c> (or <c>SHOLTO_DIR</c>) when given, else the one beside
    /// this program.</summary>
    private string AppDir(SetupRequest request) => request.Dir is null ? _appFolder : _layouts.Create(request.Dir).AppDir;

    private bool BesideSholto() =>
        File.Exists(Path.Combine(_appFolder, AppName)) || File.Exists(Path.Combine(_appFolder, AppName + WindowsExecutableSuffix));
}
