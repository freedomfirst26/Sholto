using Sholto.App.Setup.Processes;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Setup.Tests.Processes;

public sealed class ProcessRunnerTests
{
    private readonly ProcessRunner _runner = new();

    [LinuxOnlyFact("runs /bin/sh")]
    public void Capture_returns_exit_code_and_output()
    {
        var result = _runner.Capture("/bin/sh", ["-c", "echo hi; exit 3"], TimeSpan.FromSeconds(10));

        Assert.Equal(new ProcessResult(3, "hi\n"), result);
    }

    [LinuxOnlyFact("runs /bin/sh")]
    public void Capture_merges_standard_error()
    {
        var result = _runner.Capture("/bin/sh", ["-c", "echo oops 1>&2"], TimeSpan.FromSeconds(10));

        Assert.Equal(new ProcessResult(0, "oops\n"), result);
    }

    [LinuxOnlyFact("runs sleep")]
    public void Capture_kills_after_the_timeout()
    {
        var started = DateTime.UtcNow;

        var result = _runner.Capture("sleep", ["5"], TimeSpan.FromMilliseconds(200));

        Assert.NotNull(result);
        Assert.Null(result.ExitCode);
        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(4));
    }

    [Fact]
    public void A_missing_program_is_null()
    {
        const string missing = "sholto-no-such-program-4f1c";

        Assert.Null(_runner.Capture(missing, [], TimeSpan.FromSeconds(1)));
        Assert.Null(_runner.RunInteractive(missing, []));
    }

    [LinuxOnlyFact("runs /bin/sh")]
    public void RunInteractive_returns_the_exit_code()
    {
        Assert.Equal(4, _runner.RunInteractive("/bin/sh", ["-c", "exit 4"]));
    }
}
