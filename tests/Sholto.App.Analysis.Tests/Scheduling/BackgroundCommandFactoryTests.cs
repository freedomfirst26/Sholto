using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Analysis.Tests.Scheduling;

public class BackgroundCommandFactoryTests
{
    private static string[] Command(BackgroundWorkOptions options, IBackgroundToolProbe probe, params string[] args)
    {
        var psi = new BackgroundCommandFactory(Options.Create(options), probe).Create("/bin/tool", args);
        return [psi.FileName, .. psi.ArgumentList];
    }

    [Fact]
    public void Wraps_in_scope_then_idle_then_ionice_then_the_tool()
    {
        var command = Command(new BackgroundWorkOptions(), new FakeBackgroundToolProbe(true, "systemd-run", "chrt", "ionice"), "a", "b");
        Assert.Equal(
            ["systemd-run", "--user", "--scope", "--quiet", "-p", "CPUWeight=1", "-p", "IOWeight=1", "--",
             "chrt", "--idle", "0", "ionice", "-c", "3", "/bin/tool", "a", "b"],
            command);
    }

    [Fact]
    public void Skips_the_scope_when_systemd_cannot_run_one()
    {
        var command = Command(new BackgroundWorkOptions(), new FakeBackgroundToolProbe(false, "systemd-run", "chrt", "ionice"), "a");
        Assert.Equal(["chrt", "--idle", "0", "ionice", "-c", "3", "/bin/tool", "a"], command);
    }

    [Fact]
    public void Uses_only_the_helpers_that_are_installed()
    {
        var command = Command(new BackgroundWorkOptions(), new FakeBackgroundToolProbe(false, "ionice"), "a");
        Assert.Equal(["ionice", "-c", "3", "/bin/tool", "a"], command);
    }

    [Fact]
    public void Disabled_leaves_the_command_untouched()
    {
        var options = new BackgroundWorkOptions { Enabled = false };
        var psi = new BackgroundCommandFactory(Options.Create(options), new FakeBackgroundToolProbe(true, "systemd-run", "chrt", "ionice"))
            .Create("/bin/tool", ["a"]);
        Assert.Equal("/bin/tool", psi.FileName);
        Assert.Equal(["a"], psi.ArgumentList);
        Assert.False(psi.Environment.ContainsKey("OMP_NUM_THREADS"));
    }

    [Fact]
    public void Caps_the_numeric_library_threads()
    {
        var options = new BackgroundWorkOptions { ThreadsPerTool = 2 };
        var psi = new BackgroundCommandFactory(Options.Create(options), new FakeBackgroundToolProbe(false)).Create("/bin/tool", []);
        Assert.Equal("2", psi.Environment["OMP_NUM_THREADS"]);
    }
}
