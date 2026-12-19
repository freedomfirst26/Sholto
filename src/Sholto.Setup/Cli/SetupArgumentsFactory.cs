using Sholto.App.GpuPack;
using Sholto.App.Setup;

namespace Sholto.Setup.Cli;

/// <summary>
/// Reads <c>sholto-setup [install | deps | verify | check-pins | help] [options]</c>. Options: <c>--dir PATH</c>,
/// <c>--tag TAG</c>, <c>--yes</c>/<c>-y</c>, <c>--no-gpu</c>, <c>--no-stems</c>, <c>--no-run</c>,
/// <c>--os linux|windows</c> (default <paramref name="thisOs"/>), <c>--help</c>/<c>-h</c>. Options may come before or
/// after the verb; at most one verb.
/// </summary>
public sealed class SetupArgumentsFactory(GpuPackOs thisOs) : ISetupArgumentsFactory
{
    private readonly GpuPackOs _thisOs = thisOs;

    public SetupRequest Create(IReadOnlyList<string> args, bool besideSholto, string? sholtoDir)
    {
        SetupVerb? verb = null;
        string? dir = null;
        string? tag = null;
        GpuPackOs? os = null;
        bool assumeYes = false, noGpu = false, noStems = false, noRun = false, help = false;

        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "--dir":
                    dir = Value(args, ref i);
                    break;
                case "--tag":
                    tag = Value(args, ref i);
                    break;
                case "--os":
                    os = Os(Value(args, ref i));
                    break;
                case "--yes" or "-y":
                    assumeYes = true;
                    break;
                case "--no-gpu":
                    noGpu = true;
                    break;
                case "--no-stems":
                    noStems = true;
                    break;
                case "--no-run":
                    noRun = true;
                    break;
                case "--help" or "-h":
                    help = true;
                    break;
                default:
                    if (arg.StartsWith('-')) throw new SetupUsageException($"unknown option {arg}");
                    if (verb is not null) throw new SetupUsageException($"one command only, not {arg} as well");
                    verb = Verb(arg);
                    break;
            }
        }

        var chosen = help ? SetupVerb.Help : verb ?? (besideSholto ? SetupVerb.Deps : SetupVerb.Install);
        return new SetupRequest(chosen, dir ?? Blank(sholtoDir), tag, assumeYes, noGpu, noStems, noRun, os ?? _thisOs);
    }

    private SetupVerb Verb(string arg) => arg switch
    {
        "install" => SetupVerb.Install,
        "deps" => SetupVerb.Deps,
        "verify" => SetupVerb.Verify,
        "check-pins" => SetupVerb.CheckPins,
        "help" => SetupVerb.Help,
        _ => throw new SetupUsageException($"unknown command {arg}"),
    };

    private GpuPackOs Os(string value) => value switch
    {
        "linux" => GpuPackOs.Linux,
        "windows" => GpuPackOs.Windows,
        _ => throw new SetupUsageException($"--os must be linux or windows, not {value}"),
    };

    private string Value(IReadOnlyList<string> args, ref int i)
    {
        var option = args[i];
        if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            throw new SetupUsageException($"{option} needs a value");
        i++;
        return args[i];
    }

    private string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
