using System.Diagnostics;
using Sholto.App.Setup.Paths;

namespace Sholto.App.Setup.Releases;

/// <summary>Starts Sholto with the PATH a program started now would see, so tools installed a moment ago (ffmpeg on
/// the Windows User PATH) are found without a new terminal. Does not wait for it.</summary>
public sealed class AppLauncher(IEnvironmentPath path) : IAppLauncher
{
    private const string PathVariable = "PATH";

    private readonly IEnvironmentPath _path = path;

    public void Launch(InstallLayout layout)
    {
        var start = new ProcessStartInfo(layout.AppExecutable)
        {
            WorkingDirectory = layout.AppDir,
            UseShellExecute = false,
        };
        start.Environment[PathVariable] = _path.Current();
        using var process = Process.Start(start);
    }
}
