using Sholto.App.ExternalTools;
using Sholto.App.Setup.Processes;
using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.AppMenu;

/// <summary>
/// Writes the app-menu launcher, <c>sholto.desktop</c> in the user's applications folder
/// (<c>~/.local/share/applications</c>), rewritten on every run so an update keeps it right, then refreshes the
/// desktop database when <c>update-desktop-database</c> is installed. A failing refresh is ignored, as before.
/// </summary>
public sealed class LinuxDesktopEntry(
    IDesktopEntryFactory entries,
    IProcessRunner runner,
    IExternalToolFinder finder,
    string applicationsDir) : IAppMenuEntry
{
    private const string FileName = "sholto.desktop";
    private const string UpdateDatabase = "update-desktop-database";

    /// <summary>Hang guard for the database refresh, which normally takes well under a second.</summary>
    private const int UpdateDatabaseTimeoutSeconds = 30;

    private readonly IDesktopEntryFactory _entries = entries;
    private readonly IProcessRunner _runner = runner;
    private readonly IExternalToolFinder _finder = finder;
    private readonly string _applicationsDir = applicationsDir;

    public void Write(InstallLayout layout)
    {
        Directory.CreateDirectory(_applicationsDir);
        var hasIcon = File.Exists(_entries.IconPath(layout));
        File.WriteAllText(Path.Combine(_applicationsDir, FileName), _entries.Create(layout, hasIcon));

        var updater = _finder.Locate(UpdateDatabase);
        if (updater is not null) _runner.Capture(updater, [_applicationsDir], TimeSpan.FromSeconds(UpdateDatabaseTimeoutSeconds));
    }
}
