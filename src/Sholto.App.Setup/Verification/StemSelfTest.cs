using Sholto.App.Setup.Output;
using Sholto.App.Setup.Processes;

namespace Sholto.App.Setup.Verification;

/// <summary>Runs <c>&lt;appDir&gt;/sholto-stems --self-test</c> (it separates 10 s of generated audio and checks that four
/// non-empty stems come out) and reads its last line. The words are sholto-deps.sh's (check_stems).</summary>
public sealed class StemSelfTest(IProcessRunner runner, ISetupConsole console, SetupOptions options,
    string stemWorkerFileName) : IStemSelfTest
{
    private const string SelfTestArgument = "--self-test";
    private const string OkPrefix = "self-test ok";

    private readonly IProcessRunner _runner = runner;
    private readonly ISetupConsole _console = console;
    private readonly SetupOptions _options = options;
    private readonly string _stemWorkerFileName = stemWorkerFileName;

    public SelfTestResult Run(string appDir)
    {
        var worker = Path.Combine(appDir, _stemWorkerFileName);
        if (!File.Exists(worker)) return new SelfTestResult(false, "sholto-stems not found beside Sholto");

        _console.Info("Verifying stem separation with a real test run (the first run downloads Meta's htdemucs weights, 84 MB)...");
        var result = _runner.Capture(worker, [SelfTestArgument], _options.SelfTestTimeout);
        var last = LastLine(result?.Output);
        if (result?.ExitCode == 0 && last.StartsWith(OkPrefix, StringComparison.Ordinal))
            return new SelfTestResult(true, $"{worker} — {last}");

        var why = result is null ? "could not be started"
            : result.ExitCode is null ? "timed out"
            : last;
        return new SelfTestResult(false, $"{worker} (self-test failed: {why})");
    }

    private string LastLine(string? output) =>
        output?.Split('\n').Select(line => line.Trim()).LastOrDefault(line => line.Length > 0) ?? "";
}
