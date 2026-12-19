using Sholto.App.ExternalTools;
using Sholto.App.Setup.Output;
using Sholto.App.Setup.Paths;
using Sholto.App.Setup.Processes;

namespace Sholto.App.Setup.Dependencies;

/// <summary>The Windows runtime tools: ffmpeg (the shared build) from winget when none is found, then its real bin
/// folder on the User PATH, because the stem worker finds ffmpeg on PATH. The C# twin of install-deps.ps1:49-75.
/// Success means ffmpeg is findable afterwards on the PATH a program started now would see.</summary>
public sealed class WindowsRuntimeDependencies(
    IProcessRunner runner,
    IFfmpegLocator ffmpeg,
    IUserPathEditor userPath,
    IEnvironmentPath path,
    ISetupConsole console,
    SetupOptions options) : IRuntimeDependencies
{
    private const string Winget = "winget";
    private const string DownloadPage = "https://ffmpeg.org/download.html";

    private readonly IProcessRunner _runner = runner;
    private readonly IFfmpegLocator _ffmpeg = ffmpeg;
    private readonly IUserPathEditor _userPath = userPath;
    private readonly IEnvironmentPath _path = path;
    private readonly ISetupConsole _console = console;
    private readonly SetupOptions _options = options;

    private string Rerun => $@".\{ExternalToolNames.Setup}.exe deps";

    public bool Install()
    {
        var found = _ffmpeg.Find(_path.Current());
        if (found is null)
        {
            _console.Info("Installing ffmpeg (shared build) with winget...");
            var exit = _runner.RunInteractive(Winget,
                ["install", "--id", _options.FfmpegWingetId, "-e", "--accept-source-agreements", "--accept-package-agreements"]);
            if (exit is null)
            {
                _console.Warn("ffmpeg is not installed, and winget (which installs it) is missing.");
                _console.Warn("Install 'App Installer' from the Microsoft Store, then run this again:");
                _console.Warn("  " + Rerun);
                _console.Warn("Or install a shared ffmpeg build yourself: " + DownloadPage);
                return false;
            }
            // winget's exit codes include "already installed": whether ffmpeg is now findable is the real test.
            found = _ffmpeg.Find(_path.Current());
        }

        if (found is null)
        {
            _console.Warn($"ffmpeg could not be installed. Install a shared ffmpeg build ({DownloadPage}),");
            _console.Warn("put its bin folder on your PATH, then run this again:");
            _console.Warn("  " + Rerun);
            return false;
        }

        var bin = Path.GetDirectoryName(found);
        if (!string.IsNullOrEmpty(bin)) _userPath.Add(bin);
        _console.Ok($"ffmpeg  ({found})");
        return true;
    }
}
