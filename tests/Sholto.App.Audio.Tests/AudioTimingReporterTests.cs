using Microsoft.Extensions.Options;
using Sholto.TestSupport.Logging;

namespace Sholto.App.Audio.Tests;

public class AudioTimingReporterTests
{
    [Fact]
    public void The_line_names_callbacks_late_count_gap_histogram_and_gc()
    {
        var reporter = new AudioTimingReporter(Options.Create(new AudioTimingOptions()), new RecordingLog("AudioTiming"));
        var summary = new AudioTimingSummary(6000, 3, 41.25, [5, 10], [5990, 8, 2]);

        var line = reporter.Format(summary, TimeSpan.FromMilliseconds(120), TimeSpan.FromMilliseconds(12), 4, 2, 1);

        Assert.Equal(
            "audio timing: 6000 callbacks, 3 late (gap over 3x buffer), longest gap 41.3 ms; callback ms <5:5990 <10:8 >=10:2 " +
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
