using Microsoft.Extensions.Options;
using Sholto.App.Audio.Dropouts;
using Sholto.Data;
using Sholto.TestSupport.Logging;

namespace Sholto.App.Audio.Tests.Dropouts;

public class DropoutReporterTests
{
    private readonly QueuedAppThread _appThread = new();
    private readonly RecordingPublisher _publisher = new();
    private readonly StepTimeProvider _time = new();
    private readonly RecordingLog _log = new("Dropout");
    private readonly DropoutReporter _reporter;

    public DropoutReporterTests() =>
        _reporter = new DropoutReporter(_appThread, _publisher, _time, Options.Create(new DropoutOptions()), _log);

    [Fact]
    public void A_report_publishes_one_dropout_on_the_app_thread_not_the_reporting_thread()
    {
        _reporter.Report(DropoutSource.LateCallback, TimeSpan.FromMilliseconds(250), 2);

        Assert.Empty(_publisher.Dropouts);
        _appThread.Drain();
        var dropout = Assert.Single(_publisher.Dropouts);
        Assert.Equal(DropoutSource.LateCallback, dropout.Source);
        Assert.Equal(TimeSpan.FromMilliseconds(250), dropout.Lookback);
        Assert.Equal(_time.GetUtcNow(), dropout.At);
    }

    [Fact]
    public void A_second_source_seeing_the_same_tear_is_folded_into_it_but_still_logged()
    {
        _reporter.Report(DropoutSource.LateCallback, TimeSpan.Zero, 1);
        _time.Advance(TimeSpan.FromMilliseconds(600));
        _reporter.Report(DropoutSource.StreamXrun, TimeSpan.Zero, 1);
        _appThread.Drain();

        Assert.Single(_publisher.Dropouts);
        Assert.Equal(2, _log.Lines.Count);
        Assert.Contains("same tear", _log.Lines[1].Message);
    }

    [Fact]
    public void A_report_after_the_merge_window_is_a_new_dropout()
    {
        _reporter.Report(DropoutSource.StreamXrun, TimeSpan.Zero, 1);
        _time.Advance(TimeSpan.FromSeconds(1));
        _reporter.Report(DropoutSource.StreamXrun, TimeSpan.Zero, 1);
        _appThread.Drain();

        Assert.Equal(2, _publisher.Dropouts.Count);
    }

    [Fact]
    public void A_count_of_zero_reports_nothing()
    {
        _reporter.Report(DropoutSource.SinkXrun, TimeSpan.Zero, 0);
        _appThread.Drain();

        Assert.Empty(_publisher.Dropouts);
        Assert.Empty(_log.Lines);
    }
}
