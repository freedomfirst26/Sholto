using Sholto.App.GpuPack;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.Setup.Cli;

namespace Sholto.App.Setup.Tests.Cli;

public sealed class SetupCliTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly RecordingSetupFlowFactory _flows = new();
    private readonly StubSelfRelauncher _relauncher = new();
    private readonly StringWriter _output = new();

    public void Dispose() => _temp.Dispose();

    private SetupCli Cli(bool ownsConsole = false, string input = "") => new(
        new SetupArgumentsFactory(GpuPackOs.Linux),
        _flows,
        new InstallLayoutFactory(new SetupOptions(), windows: false, _temp.Path, _temp.Path),
        _relauncher,
        new StubConsoleOwnership(ownsConsole),
        _output,
        new StringReader(input),
        _temp.Path,
        Path.Combine(_temp.Path, "sholto-setup"),
        sholtoDir: null);

    [Fact]
    public async Task A_usage_error_exits_2_with_the_usage()
    {
        var exit = await Cli().RunAsync(["--fast"], CancellationToken.None);

        Assert.Equal(SetupExitCodes.Usage, exit);
        Assert.Contains("sholto-setup: unknown option --fast", _output.ToString());
        Assert.Contains("Usage: sholto-setup", _output.ToString());
        Assert.Empty(_flows.Requests);
    }

    [Fact]
    public async Task Help_exits_0()
    {
        var exit = await Cli().RunAsync(["--help"], CancellationToken.None);

        Assert.Equal(SetupExitCodes.Ok, exit);
        Assert.StartsWith("Usage: sholto-setup", _output.ToString());
        Assert.Empty(_flows.Requests);
    }

    [Theory]
    [InlineData("install", "install")]
    [InlineData("deps", "deps")]
    [InlineData("check-pins", "check-pins Linux")]
    public async Task Each_verb_runs_on_the_flow(string verb, string call)
    {
        _flows.Flow.Exit = SetupExitCodes.Failed;

        var exit = await Cli().RunAsync([verb], CancellationToken.None);

        Assert.Equal(SetupExitCodes.Failed, exit);
        Assert.Equal([call], _flows.Flow.Calls);
    }

    [Fact]
    public async Task Verify_checks_the_Sholto_beside_this_program()
    {
        await Cli().RunAsync(["verify"], CancellationToken.None);

        Assert.Equal(["verify " + _temp.Path], _flows.Flow.Calls);
    }

    [Fact]
    public async Task Verify_with_a_dir_checks_that_install()
    {
        var dir = Path.Combine(_temp.Path, "elsewhere");

        await Cli().RunAsync(["verify", "--dir", dir], CancellationToken.None);

        Assert.Equal(["verify " + dir], _flows.Flow.Calls);
    }

    [Fact]
    public async Task No_verb_beside_Sholto_runs_deps()
    {
        File.WriteAllText(Path.Combine(_temp.Path, "Sholto"), "");

        await Cli().RunAsync([], CancellationToken.None);

        Assert.Equal(["deps"], _flows.Flow.Calls);
    }

    [Fact]
    public async Task Yes_reaches_the_flow_factory()
    {
        await Cli().RunAsync(["install", "-y", "--no-run"], CancellationToken.None);

        var request = Assert.Single(_flows.Requests);
        Assert.True(request.AssumeYes);
        Assert.True(request.NoRun);
    }

    [Fact]
    public async Task Install_from_inside_the_swapped_folder_reruns_from_a_copy()
    {
        _relauncher.Inside = true;
        _relauncher.Exit = 7;
        string[] args = ["install", "--tag", "v1.5.0"];

        var exit = await Cli().RunAsync(args, CancellationToken.None);

        Assert.Equal(7, exit);
        Assert.Equal(args, _relauncher.RelaunchedWith);
        Assert.Empty(_flows.Requests);
    }

    [Fact]
    public async Task Only_install_reruns_from_a_copy()
    {
        _relauncher.Inside = true;

        await Cli().RunAsync(["deps"], CancellationToken.None);

        Assert.Null(_relauncher.RelaunchedWith);
        Assert.Equal(["deps"], _flows.Flow.Calls);
    }

    [Fact]
    public async Task A_double_clicked_console_waits_for_Enter()
    {
        var input = new StringReader("\nleft over\n");
        var cli = new SetupCli(new SetupArgumentsFactory(GpuPackOs.Linux), _flows,
            new InstallLayoutFactory(new SetupOptions(), false, _temp.Path, _temp.Path), _relauncher,
            new StubConsoleOwnership(true), _output, input, _temp.Path, Path.Combine(_temp.Path, "sholto-setup"), null);

        await cli.RunAsync(["deps"], CancellationToken.None);

        Assert.EndsWith("Press Enter to close." + Environment.NewLine, _output.ToString());
        Assert.Equal("left over", input.ReadLine());
    }

    [Fact]
    public async Task A_double_clicked_console_waits_after_a_usage_error_too()
    {
        await Cli(ownsConsole: true).RunAsync(["--fast"], CancellationToken.None);

        Assert.Contains("Press Enter to close.", _output.ToString());
    }

    [Fact]
    public async Task A_shared_console_does_not_wait()
    {
        await Cli(ownsConsole: false).RunAsync(["deps"], CancellationToken.None);

        Assert.DoesNotContain("Press Enter", _output.ToString());
    }
}
