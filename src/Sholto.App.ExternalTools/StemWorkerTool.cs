using System.Globalization;
using System.Text.RegularExpressions;

using Sholto.App.Analysis;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.ToolBoundary;

namespace Sholto.App.ExternalTools;

/// <summary>Descriptor for the bundled stem worker (<c>sholto-stems</c>, htdemucs through ONNX Runtime). Optional — callers keep
/// using whatever they had (undecoded / mono mix) if this fails. Postcondition: the four named stem files exist AND are
/// non-empty under <c>&lt;workDir&gt;/htdemucs/</c> — exit code 0 alone is exactly the condition that silently produced zero
/// stems on 5 Sep 2026.</summary>
/// <summary>Takes the expected output paths by value (computed once by the caller)
/// rather than a back-reference to the analyser that owns them — Verify only ever
/// needed the paths for this one call, not the whole collaborator.</summary>
internal sealed class StemWorkerTool(StemPaths expectedPaths, StemDevice device, IToolOutcomeFactory outcomes) : IToolDefinition<StemPaths>
{
    private readonly IToolOutcomeFactory _outcomes = outcomes;
    private readonly StemPaths _expectedPaths = expectedPaths;
    private readonly StemDevice _device = device;

    public string Name => AnalysisSteps.Stems;
    public string BinaryName => ExternalToolNames.StemWorker;
    public bool IsRequired => false;

    // tqdm-shaped: " 40%|####      | 10/25" — anchored so a prose line that merely happens to contain a '%'
    // is never mistaken for progress. The worker prints this shape on stderr.
    private readonly Regex ProgressRx = new(@"^\s*(\d{1,3})%\|", RegexOptions.Compiled);

    // --filename "{stem}.{ext}" flattens the per-track nesting down to <out>/<model>/vocals.wav; the worker
    // still appends its own <model>/ (StemPaths.ModelDir) subfolder unconditionally. The worker keeps the stem worker's
    // command line, so every stem cache written by stem worker before stays valid.
    // -d is always explicit: the worker picking its own device would let the scheduling assumption (CPU-bound)
    // and the reality (CUDA) drift apart. The probe (--probe-device) decided it once, at start-up.
    public IReadOnlyList<string> BuildArgs(ToolInput toolInput) =>
        new[]
        {
            "-d", _device == StemDevice.Cuda ? "cuda" : "cpu",
            "--out", toolInput.WorkDir, "--filename", "{stem}.{ext}", toolInput.Input,
        };

    public bool TryParseProgress(string line, out double progress)
    {
        var m = ProgressRx.Match(line);
        if (m.Success &&
            int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pct))
        {
            progress = Math.Clamp(pct / 100.0, 0.0, 1.0);
            return true;
        }
        progress = 0;
        return false;
    }

    public ToolOutcome<StemPaths> Verify(ToolInput toolInput, string stdout, int exitCode)
    {
        if (exitCode == 2)
            return _outcomes.Failure<StemPaths>("sholto-stems could not prepare the stem model (exit code 2): it needs an internet connection the first time, to download Meta's htdemucs weights");
        if (exitCode != 0)
            return _outcomes.Failure<StemPaths>($"sholto-stems exited with code {exitCode}");

        var paths = _expectedPaths;
        if (!paths.All.All(p => File.Exists(p) && new FileInfo(p).Length > 0))
            return _outcomes.Failure<StemPaths>(
                "sholto-stems exited 0 but expected stem files are missing or empty");

        return _outcomes.Success(paths);
    }
}
