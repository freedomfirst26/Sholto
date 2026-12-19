using Sholto.App.ExternalTools;
using Sholto.App.Setup.Output;
using Sholto.App.Setup.Processes;

namespace Sholto.App.Setup.Dependencies;

/// <summary>
/// The Linux runtime tools (install-deps.sh steps 1-2): <c>sudo apt-get install</c> of ffmpeg and the libraries the
/// app loads (libpulse0 for the audio engine, libfontconfig1 and libglib2.0-0 for Skia/Avalonia), then the
/// unversioned <c>libpulse.so</c> link miniaudio dlopens, which most distros do not ship. Success means ffmpeg is
/// findable the way the app finds it (<see cref="IExternalToolFinder"/>), whatever apt said.
/// </summary>
public sealed class LinuxRuntimeDependencies(
    IProcessRunner runner,
    IExternalToolFinder finder,
    ISetupConsole console,
    SetupOptions options) : IRuntimeDependencies
{
    private const string Sudo = "sudo";
    private const string AptGet = "apt-get";
    private const string LibPulseLink = "libpulse.so";
    private const string LibPulseVersioned = "libpulse.so.0";

    private readonly IProcessRunner _runner = runner;
    private readonly IExternalToolFinder _finder = finder;
    private readonly ISetupConsole _console = console;
    private readonly SetupOptions _options = options;

    public bool Install()
    {
        if (_finder.Locate(AptGet) is null)
        {
            _console.Warn($"{AptGet} not found: install {PackageList()} with your package manager");
        }
        else
        {
            InstallPackages();
            LinkLibPulse();
        }

        var ffmpeg = _finder.Locate(ExternalToolNames.Ffmpeg);
        if (ffmpeg is null)
        {
            _console.Warn($"{ExternalToolNames.Ffmpeg} not found: Sholto cannot read M4A/AAC files without it");
            return false;
        }

        _console.Ok($"{ExternalToolNames.Ffmpeg}  ({ffmpeg})");
        return true;
    }

    private void InstallPackages()
    {
        var updated = _runner.RunInteractive(Sudo, [AptGet, "update", "-q"]);
        if (updated != 0) _console.Warn($"{AptGet} update failed; installing from the package lists already on this computer");

        var installed = _runner.RunInteractive(Sudo, [AptGet, "install", "-y", .. _options.AptPackages]);
        if (installed == 0) _console.Ok("ffmpeg + runtime libraries");
        else _console.Warn($"{AptGet} install failed: install {PackageList()} by hand");
    }

    /// <summary>Links <c>libpulse.so</c> to <c>libpulse.so.0</c> when only the versioned library exists. A distro
    /// without the library folder (not Debian/Ubuntu layout) is skipped silently.</summary>
    private void LinkLibPulse()
    {
        var dir = _options.LinuxLibraryDir;
        if (!Directory.Exists(dir)) return;
        var link = Path.Combine(dir, LibPulseLink);
        if (File.Exists(link)) return;
        if (!File.Exists(Path.Combine(dir, LibPulseVersioned))) return;

        if (_runner.RunInteractive(Sudo, ["ln", "-sf", LibPulseVersioned, link]) == 0) _console.Ok(LibPulseLink);
        else _console.Warn($"Could not link {LibPulseLink}. Run: sudo ln -sf {LibPulseVersioned} {link}");
    }

    /// <summary>"a, b, c and d".</summary>
    private string PackageList()
    {
        var packages = _options.AptPackages;
        return packages.Count <= 1
            ? string.Join("", packages)
            : string.Join(", ", packages.Take(packages.Count - 1)) + " and " + packages[^1];
    }
}
