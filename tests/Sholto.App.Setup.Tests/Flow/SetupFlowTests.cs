using Sholto.App.GpuPack;
using Sholto.App.Setup.Flow;
using Sholto.App.Setup.Gpu;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.App.Setup.Verification;

namespace Sholto.App.Setup.Tests.Flow;

public sealed class SetupFlowTests : IDisposable
{
    private readonly TempFolder _root = new();
    private readonly InstallLayout _layout;
    private readonly RecordingSetupSteps _steps;
    private readonly RecordingConsole _console = new();
    private readonly SetupFlow _flow;

    public SetupFlowTests()
    {
        _layout = new InstallLayout(_root.Path, _root.Path, Path.Combine(_root.Path, ".version"),
            Path.Combine(_root.Path, "Sholto"), Path.Combine(_root.Path, "sholto-setup"), false);
        _steps = new RecordingSetupSteps(_layout);
        _flow = new SetupFlow(_steps, _steps, _steps, _steps, _steps, _steps, _steps, _steps, _steps, _steps, _steps,
            _console);
    }

    public void Dispose() => _root.Dispose();

    private static SetupRequest Request(SetupVerb verb = SetupVerb.Install, bool noGpu = false, bool noStems = false,
        bool noRun = false) => new(verb, "/some/dir", "v1.5.0", false, noGpu, noStems, noRun, null);

    private string? VersionFile => File.Exists(_layout.VersionFile) ? File.ReadAllText(_layout.VersionFile).Trim() : null;

    [Fact]
    public async Task A_fresh_install_runs_every_step_in_order()
    {
        var exit = await _flow.InstallAsync(Request(), CancellationToken.None);

        Assert.Equal(SetupExitCodes.Ok, exit);
        Assert.Equal(["guard", "find", "folder", "runtime", "gpu", "realtime", "menu", "launch"], _steps.Log);
        Assert.Equal("v1.5.0", VersionFile);
        Assert.Equal("/some/dir", _steps.RequestedDir);
        Assert.Equal("v1.5.0", _steps.RequestedTag);
        Assert.Equal("heading: Sholto — install", _console.Lines[0]);
        Assert.Contains($"info: downloading v1.5.0 into {_layout.AppDir}", _console.Lines);
        Assert.Contains($"ok: done: {_layout.AppExecutable}", _console.Lines);
        Assert.Contains($"info: Next time, open Sholto from your app menu, or run: {_layout.AppExecutable}", _console.Lines);
    }

    [Fact]
    public async Task A_current_install_skips_download_and_tools()
    {
        File.WriteAllText(_layout.VersionFile, "v1.5.0\n");
        File.WriteAllText(_layout.AppExecutable, "");

        var exit = await _flow.InstallAsync(Request(), CancellationToken.None);

        Assert.Equal(SetupExitCodes.Ok, exit);
        Assert.Equal(["guard", "find", "menu", "launch"], _steps.Log);
        Assert.Contains($"info: v1.5.0 is already installed in {_layout.AppDir}", _console.Lines);
    }

    [Fact]
    public async Task A_matching_version_without_Sholto_is_not_current()
    {
        File.WriteAllText(_layout.VersionFile, "v1.5.0\n");

        await _flow.InstallAsync(Request(), CancellationToken.None);

        Assert.Contains("folder", _steps.Log);
    }

    [Fact]
    public async Task Failed_tools_write_the_menu_but_not_the_version_and_do_not_launch()
    {
        _steps.RuntimeReady = false;

        var exit = await _flow.InstallAsync(Request(), CancellationToken.None);

        Assert.Equal(SetupExitCodes.Failed, exit);
        Assert.Equal(["guard", "find", "folder", "runtime", "gpu", "realtime", "menu"], _steps.Log);
        Assert.Null(VersionFile);
        var warn = Assert.Single(_console.Lines, line => line.StartsWith("warn: Sholto is installed", StringComparison.Ordinal));
        Assert.Equal("warn: Sholto is installed, but its tools are not ready (see above). Fix the problem, then run: "
                     + $"{_layout.SetupExecutable} deps", warn);
        Assert.EndsWith("sholto-setup deps", warn);
    }

    [Fact]
    public async Task A_gpu_pack_failure_is_not_fatal()
    {
        _steps.GpuOutcome = GpuPackOutcome.Failed;

        var exit = await _flow.InstallAsync(Request(), CancellationToken.None);

        Assert.Equal(SetupExitCodes.Ok, exit);
        Assert.Equal("v1.5.0", VersionFile);
        Assert.Contains("launch", _steps.Log);
    }

    [Fact]
    public async Task A_running_sholto_stops_everything()
    {
        _steps.Running = true;

        var exit = await _flow.InstallAsync(Request(), CancellationToken.None);

        Assert.Equal(SetupExitCodes.Failed, exit);
        Assert.Equal(["guard"], _steps.Log);
        Assert.Contains($"warn: Sholto is running from {_layout.AppDir} - close Sholto and run this again.", _console.Lines);
    }

    [Fact]
    public async Task No_release_is_a_failure()
    {
        _steps.Release = null;

        var exit = await _flow.InstallAsync(Request(), CancellationToken.None);

        Assert.Equal(SetupExitCodes.Failed, exit);
        Assert.Equal(["guard", "find"], _steps.Log);
        Assert.Null(VersionFile);
    }

    [Fact]
    public async Task A_failed_download_leaves_no_version_and_runs_no_tools()
    {
        _steps.FolderInstalls = false;

        var exit = await _flow.InstallAsync(Request(), CancellationToken.None);

        Assert.Equal(SetupExitCodes.Failed, exit);
        Assert.Equal(["guard", "find", "folder"], _steps.Log);
        Assert.Null(VersionFile);
    }

    [Fact]
    public async Task No_run_does_not_launch()
    {
        var exit = await _flow.InstallAsync(Request(noRun: true), CancellationToken.None);

        Assert.Equal(SetupExitCodes.Ok, exit);
        Assert.DoesNotContain("launch", _steps.Log);
        Assert.Equal("v1.5.0", VersionFile);
    }

    [Fact]
    public async Task No_gpu_asks_the_installer_to_skip()
    {
        await _flow.InstallAsync(Request(noGpu: true), CancellationToken.None);
        Assert.True(_steps.GpuSkip);
    }

    [Fact]
    public async Task Without_no_gpu_the_installer_does_not_skip()
    {
        await _flow.DepsAsync(Request(SetupVerb.Deps), CancellationToken.None);
        Assert.False(_steps.GpuSkip);
    }

    [Fact]
    public async Task Deps_runs_tools_then_gpu_then_realtime()
    {
        var exit = await _flow.DepsAsync(Request(SetupVerb.Deps), CancellationToken.None);

        Assert.Equal(SetupExitCodes.Ok, exit);
        Assert.Equal(["runtime", "gpu", "realtime"], _steps.Log);
        Assert.Equal("heading: Sholto — runtime dependencies", _console.Lines[0]);
        Assert.Equal("ok: Done.", _console.Lines[^1]);
    }

    [Theory]
    [InlineData(true, GpuPackOutcome.Failed, SetupExitCodes.Ok)]
    [InlineData(true, GpuPackOutcome.Skipped, SetupExitCodes.Ok)]
    [InlineData(false, GpuPackOutcome.Installed, SetupExitCodes.Failed)]
    [InlineData(false, GpuPackOutcome.Failed, SetupExitCodes.Failed)]
    public async Task Deps_fails_only_when_the_tools_fail(bool runtimeReady, GpuPackOutcome gpu, int expected)
    {
        _steps.RuntimeReady = runtimeReady;
        _steps.GpuOutcome = gpu;

        Assert.Equal(expected, await _flow.DepsAsync(Request(SetupVerb.Deps), CancellationToken.None));
    }

    [Fact]
    public async Task Verify_passes_when_stems_work()
    {
        var exit = await _flow.VerifyAsync(Request(SetupVerb.Verify), "/opt/sholto", CancellationToken.None);

        Assert.Equal(SetupExitCodes.Ok, exit);
        Assert.Equal("/opt/sholto", _steps.StemsAppDir);
        Assert.Equal("heading: Sholto — verify", _console.Lines[0]);
        Assert.Contains("ok: stems working  (sholto-stems — self-test ok (cpu)) — test separation produced 4 stems",
            _console.Lines);
    }

    [Fact]
    public async Task Verify_fails_when_stems_are_broken()
    {
        _steps.StemResult = new SelfTestResult(false, "sholto-stems not found beside Sholto");

        var exit = await _flow.VerifyAsync(Request(SetupVerb.Verify), "/opt/sholto", CancellationToken.None);

        Assert.Equal(SetupExitCodes.Failed, exit);
        Assert.Contains("warn: stems NOT working  (sholto-stems not found beside Sholto) — stems will be missing",
            _console.Lines);
    }

    [Fact]
    public async Task No_stems_turns_the_failure_into_a_note()
    {
        _steps.StemResult = new SelfTestResult(false, "sholto-stems not found beside Sholto");

        var exit = await _flow.VerifyAsync(Request(SetupVerb.Verify, noStems: true), "/opt/sholto", CancellationToken.None);

        Assert.Equal(SetupExitCodes.Ok, exit);
        Assert.Contains("info: stems not working  (sholto-stems not found beside Sholto) — fine with --no-stems, stems are off",
            _console.Lines);
        Assert.DoesNotContain(_console.Lines, line => line.StartsWith("warn:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Verify_reports_realtime_and_the_gpu_pack()
    {
        await _flow.VerifyAsync(Request(SetupVerb.Verify), "/opt/sholto", CancellationToken.None);

        Assert.Equal(["stems", "report", "status"], _steps.Log);
        Assert.Equal("info: GPU pack not installed", _console.Lines[^1]);
    }

    [Theory]
    [InlineData(true, SetupExitCodes.Ok)]
    [InlineData(false, SetupExitCodes.Failed)]
    public async Task Check_pins_exits_by_the_checker(bool match, int expected)
    {
        _steps.PinsMatch = match;

        Assert.Equal(expected, await _flow.CheckPinsAsync(GpuPackOs.Windows, CancellationToken.None));
        Assert.Equal(["pins"], _steps.Log);
    }
}
