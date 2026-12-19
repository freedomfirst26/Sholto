using Sholto.App.Setup.Processes;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.App.Setup.Verification;

namespace Sholto.App.Setup.Tests.Verification;

public sealed class StemSelfTestTests : IDisposable
{
    private readonly TempFolder _app = new();
    private readonly RecordingProcessRunner _runner = new();
    private readonly RecordingConsole _console = new();
    private readonly string _worker;

    public StemSelfTestTests() => _worker = Path.Combine(_app.Path, "sholto-stems");

    public void Dispose() => _app.Dispose();

    private SelfTestResult Run() => new StemSelfTest(_runner, _console, new SetupOptions(), "sholto-stems").Run(_app.Path);

    [Fact]
    public void An_ok_last_line_passes()
    {
        File.WriteAllText(_worker, "");
        _runner.Script(_worker, new ProcessResult(0, "separating...\nself-test ok (cuda)\n\n"));

        var result = Run();

        Assert.True(result.Ok);
        Assert.Equal($"{_worker} — self-test ok (cuda)", result.Detail);
        Assert.Equal([$"{_worker} --self-test"], _runner.Calls);
        Assert.Equal(
            ["info: Verifying stem separation with a real test run (the first run downloads Meta's htdemucs weights, 84 MB)..."],
            _console.Lines);
    }

    [Fact]
    public void Exit_0_with_another_last_line_fails()
    {
        File.WriteAllText(_worker, "");
        _runner.Script(_worker, new ProcessResult(0, "self-test ok (cpu)\nsomething else\n"));

        var result = Run();

        Assert.False(result.Ok);
        Assert.Equal($"{_worker} (self-test failed: something else)", result.Detail);
    }

    [Fact]
    public void A_non_zero_exit_fails()
    {
        File.WriteAllText(_worker, "");
        _runner.Script(_worker, new ProcessResult(1, "self-test ok (cpu)\n"));

        Assert.False(Run().Ok);
    }

    [Fact]
    public void A_timeout_fails()
    {
        File.WriteAllText(_worker, "");
        _runner.Script(_worker, new ProcessResult(null, ""));

        var result = Run();

        Assert.False(result.Ok);
        Assert.Equal($"{_worker} (self-test failed: timed out)", result.Detail);
    }

    [Fact]
    public void No_worker_file_runs_nothing()
    {
        var result = Run();

        Assert.False(result.Ok);
        Assert.Equal("sholto-stems not found beside Sholto", result.Detail);
        Assert.Empty(_runner.Calls);
        Assert.Empty(_console.Lines);
    }
}
