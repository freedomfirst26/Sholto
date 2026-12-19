using Sholto.App.Setup.AppMenu;
using Sholto.App.Setup.Processes;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Dependencies;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.AppMenu;

public sealed class LinuxDesktopEntryTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly RecordingProcessRunner _runner = new();
    private readonly DesktopEntryFactory _factory = new(new SetupOptions());

    public void Dispose() => _folder.Dispose();

    private string Applications => Path.Combine(_folder.Path, "share", "applications");

    private string App => Path.Combine(_folder.Path, "sholto");

    [Fact]
    public void It_writes_sholto_desktop_in_the_applications_folder()
    {
        Entry(new StubToolFinder()).Write(Layout());

        var written = File.ReadAllText(Path.Combine(Applications, "sholto.desktop"));
        Assert.Equal(_factory.Create(Layout(), hasIcon: false), written);
    }

    [Fact]
    public void The_icon_line_appears_when_the_release_ships_the_icon()
    {
        Directory.CreateDirectory(App);
        File.WriteAllText(Path.Combine(App, "sholto.png"), "");

        Entry(new StubToolFinder()).Write(Layout());

        Assert.Contains("Icon=" + Path.Combine(App, "sholto.png"), File.ReadAllText(Path.Combine(Applications, "sholto.desktop")));
    }

    [Fact]
    public void It_refreshes_the_desktop_database_only_when_the_tool_is_found()
    {
        Entry(new StubToolFinder()).Write(Layout());
        Assert.Empty(_runner.Calls);

        Entry(new StubToolFinder().With("update-desktop-database", "/usr/bin/update-desktop-database")).Write(Layout());
        Assert.Equal(["/usr/bin/update-desktop-database " + Applications], _runner.Calls);
    }

    [Fact]
    public void A_failing_refresh_is_ignored()
    {
        _runner.Script("/usr/bin/update-desktop-database", new ProcessResult(1, "boom"));

        Entry(new StubToolFinder().With("update-desktop-database", "/usr/bin/update-desktop-database")).Write(Layout());

        Assert.True(File.Exists(Path.Combine(Applications, "sholto.desktop")));
    }

    private LinuxDesktopEntry Entry(StubToolFinder finder) => new(_factory, _runner, finder, Applications);

    private InstallLayout Layout() =>
        new(App, App, Path.Combine(App, ".version"), Path.Combine(App, "Sholto"), Path.Combine(App, "sholto-setup"), false);
}
