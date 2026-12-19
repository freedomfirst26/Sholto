using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Releases;

public sealed class SelfRelauncherTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "Sholto");
    private static readonly string App = Path.Combine(Root, "app");

    private static InstallLayout Layout(bool replaceWhole) => new(Root, App, Path.Combine(Root, ".version"),
        Path.Combine(App, "Sholto.exe"), Path.Combine(App, "sholto-setup.exe"), replaceWhole);

    [Theory]
    [InlineData(true, true, true)]     // swap layout, running from inside the app folder: must move out
    [InlineData(true, false, false)]   // swap layout, running from a download folder
    [InlineData(false, true, false)]   // overlay layout (Linux): files are renamed over, a running exe is fine
    [InlineData(false, false, false)]
    public void It_relaunches_only_from_inside_a_folder_that_is_replaced_whole(bool replaceWhole, bool inside, bool expected)
    {
        var process = inside
            ? Path.Combine(App, "sholto-setup.exe")
            : Path.Combine(Path.GetTempPath(), "Downloads", "sholto-setup.exe");

        Assert.Equal(expected, new SelfRelauncher(new RecordingProcessRunner()).ShouldRelaunch(Layout(replaceWhole), process));
    }

    [Fact]
    public void A_folder_that_only_starts_the_same_is_not_inside()
    {
        var process = Path.Combine(Root, "app-tools", "sholto-setup.exe");

        Assert.False(new SelfRelauncher(new RecordingProcessRunner()).ShouldRelaunch(Layout(true), process));
    }

    [Fact]
    public void Relaunch_runs_a_temp_copy_with_the_same_arguments_and_returns_its_exit_code()
    {
        using var folder = new TempFolder();
        var exe = Path.Combine(folder.Path, "sholto-setup.exe");
        File.WriteAllText(exe, "setup");
        var runner = new RecordingProcessRunner();
        var relauncher = new SelfRelauncher(runner);

        var exit = relauncher.Relaunch(exe, ["install", "--tag", "v1.5.0"]);

        Assert.Equal(0, exit);
        var call = Assert.Single(runner.Calls);
        Assert.StartsWith(Path.Combine(Path.GetTempPath(), "sholto-setup-"), call, StringComparison.Ordinal);
        Assert.EndsWith(Path.DirectorySeparatorChar + "sholto-setup.exe install --tag v1.5.0", call, StringComparison.Ordinal);
        Assert.True(File.Exists(exe));
    }
}
