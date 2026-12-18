using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Stems;
using System.Diagnostics;
using Sholto.App.Analysis.ToolBoundary;
using Sholto.App.Analysis.Reporting;

namespace Sholto.App.ExternalTools.Tests;

/// <summary>
/// End-to-end proof against the real tools on this machine — mirrors the pattern
/// FfmpegDecodeStrategyTests uses (skip rather than fail when a tool isn't
/// installed), so CI machines without the stem worker built don't fail here.
/// </summary>
public class RealToolIntegrationTests
{
    private readonly ExternalToolFinder _finder =
        new(new ExternalToolOptionsFactory(new ExternalToolCatalog()).ForCurrentPlatform());
    private readonly ExternalToolRunner _runner = new(new ToolOutcomeFactory());

    private string CreateSineWavFixture(double seconds = 2.0)
    {
        var ffmpeg = _finder.Locate("ffmpeg") ?? "ffmpeg";
        var path = Path.Combine(Path.GetTempPath(), $"sholto_test_sine_{Guid.NewGuid():N}.wav");
        var psi = new ProcessStartInfo
        {
            FileName = ffmpeg,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add("-y");
        psi.ArgumentList.Add("-f"); psi.ArgumentList.Add("lavfi");
        psi.ArgumentList.Add("-i"); psi.ArgumentList.Add("sine=frequency=440:sample_rate=44100:duration=" +
            seconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        psi.ArgumentList.Add(path);
        using var proc = Process.Start(psi)!;
        proc.WaitForExit();
        if (proc.ExitCode != 0)
            throw new InvalidOperationException("failed to generate wav fixture: " + proc.StandardError.ReadToEnd());
        return path;
    }

    [Fact]
    public async Task Stem_worker_real_binary_produces_four_nonempty_stems()
    {
        var workerPath = _finder.Locate(ExternalToolNames.StemWorker);
        if (workerPath is null) return;

        var cacheRoot = Path.Combine(Path.GetTempPath(), $"sholto_test_stems_{Guid.NewGuid():N}");
        var workerSession = new ConfiguredTool(_runner, workerPath);
        var step = new ToolStemAnalysisStep(workerSession, _ => cacheRoot, new FixedStemDevice(StemDevice.Cpu), new ToolOutcomeFactory());
        var fixture = CreateSineWavFixture(3.0);
        try
        {
            var stems = await step.AnalyzeAsync(fixture, new NullAnalysisReporter());
            foreach (var s in stems.All)
            {
                Assert.True(File.Exists(s), $"missing stem file {s}");
                Assert.True(new FileInfo(s).Length > 0, $"empty stem file {s}");
            }
        }
        finally
        {
            File.Delete(fixture);
        }
    }
}
