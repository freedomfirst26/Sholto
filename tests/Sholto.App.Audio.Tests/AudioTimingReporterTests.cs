using Microsoft.Extensions.Options;
using Sholto.TestSupport.Logging;

namespace Sholto.App.Audio.Tests;

public class AudioTimingReporterTests
{
    [Fact]
    public void The_line_names_callbacks_misses_percentiles_late_count_and_gc()
    {
        var reporter = new AudioTimingReporter(Options.Create(new AudioTimingOptions()), new RecordingLog("AudioTiming"));
        var summary = new AudioTimingSummary(
            new CallbackTimingSnapshot(1, [990, 9, 0, 1, 0], 2, 3.5),
            new CallbackTimingSnapshot(10, [0, 0, 998, 1, 1], 3, 41.25),
            20);

        var line = reporter.Format(summary, TimeSpan.FromMilliseconds(120), TimeSpan.FromMilliseconds(12), 4, 2, 1);

        Assert.Equal(
            "audio timing: 1000 callbacks, 2 over the 20 ms deadline; callback ms p50 1.00 p99 1.00 p99.9 2.00 max 3.50; " +
            "wake-up gap ms p50 30.00 p99 30.00 max 41.25, 3 late (gap over 3x buffer) " +
            "| GC pause 120 ms total (+12 this interval), collections gen0=4 gen1=2 gen2=1",
            line);
    }

    [Fact]
    public void Stop_without_start_logs_nothing()
    {
        var log = new RecordingLog("AudioTiming");
        new AudioTimingReporter(Options.Create(new AudioTimingOptions()), log).Stop();
        Assert.Empty(log.Lines);
    }
}
