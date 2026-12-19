using Microsoft.Extensions.Options;
using Sholto.App.Audio.Dropouts;
using Sholto.Data;

namespace Sholto.App.Audio.Tests.Dropouts;

public class DropoutWatchingTimingReporterTests
{
    private readonly RecordingDropoutReporter _reporter = new();
    private long _late;

    private AudioTimingSummary Summary() =>
        new(new CallbackTimingSnapshot(1, [1000, 0], 0, 0), new CallbackTimingSnapshot(1, [1000, 0], _late, 10), 20);

    private DropoutWatchingTimingReporter Started()
    {
        var watcher = new DropoutWatchingTimingReporter(new NoTimingReporter(), _reporter,
            Options.Create(new DropoutOptions { LateCallbackPollInterval = TimeSpan.FromHours(1) }));
        watcher.Start(Summary);
        return watcher;
    }

    [Fact]
    public void New_late_callbacks_are_reported_once()
    {
        var watcher = Started();
        _late = 3;
        watcher.PollNow();
        watcher.PollNow();

        var report = Assert.Single(_reporter.Reports);
        Assert.Equal((DropoutSource.LateCallback, 3), (report.Source, report.Count));
    }

    [Fact]
    public void Callbacks_that_were_already_late_when_it_started_are_not_dropouts()
    {
        _late = 7;
        var watcher = Started();
        watcher.PollNow();

        Assert.Empty(_reporter.Reports);
    }

    [Fact]
    public void A_counter_that_restarts_from_zero_is_not_a_dropout()
    {
        _late = 7;
        var watcher = Started();
        _late = 0;
        watcher.PollNow();

        Assert.Empty(_reporter.Reports);
    }

    private sealed class NoTimingReporter : IAudioTimingReporter
    {
        public void Start(Func<AudioTimingSummary?> source)
        {
        }

        public void Stop()
        {
        }
    }
}
