using Sholto.App.ExternalTools;

namespace Sholto.App.Setup.Releases;

/// <summary>The install layout per OS. Linux: <c>~/sholto</c>, unpacked over (the folder may hold the user's own
/// files). Windows: <c>%LOCALAPPDATA%\Sholto\app</c>, replaced whole; the library and caches sit beside it.</summary>
public sealed class InstallLayoutFactory(SetupOptions options, bool windows, string userProfile, string localAppData)
    : IInstallLayoutFactory
{
    private const string AppName = "Sholto";
    private const string WindowsExecutableSuffix = ".exe";

    private readonly SetupOptions _options = options;
    private readonly bool _windows = windows;
    private readonly string _userProfile = userProfile;
    private readonly string _localAppData = localAppData;

    public InstallLayout Create(string? dir)
    {
        if (_windows)
        {
            var root = dir is null ? Path.Combine(_localAppData, _options.WindowsInstallFolder) : Path.GetFullPath(dir);
            var app = Path.Combine(root, _options.WindowsAppFolder);
            return new InstallLayout(root, app, Path.Combine(root, _options.VersionFileName),
                Path.Combine(app, AppName + WindowsExecutableSuffix),
                Path.Combine(app, ExternalToolNames.Setup + WindowsExecutableSuffix),
                ReplaceWholeAppDir: true);
        }

        var linuxRoot = dir is null ? Path.Combine(_userProfile, _options.LinuxInstallFolder) : Path.GetFullPath(dir);
        return new InstallLayout(linuxRoot, linuxRoot, Path.Combine(linuxRoot, _options.VersionFileName),
            Path.Combine(linuxRoot, AppName), Path.Combine(linuxRoot, ExternalToolNames.Setup),
            ReplaceWholeAppDir: false);
    }
}
