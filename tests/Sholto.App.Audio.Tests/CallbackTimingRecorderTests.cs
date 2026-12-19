namespace Sholto.App.Audio.Tests;

public class CallbackTimingRecorderTests
{
    // 48 kHz and a clock of 1000 ticks a second, so one tick is one millisecond and a 960-frame buffer has a 20 ms deadline.
    private const int Frames = 960;
    private readonly CallbackTimingRecorder _recorder =
        new(new CallbackTimingHistogram(0.25, 200), new CallbackTimingHistogram(0.25, 400), 48000, 1000, 3.0);

    [Fact]
    public void A_callback_within_the_buffer_period_is_not_a_miss()
    {
        _recorder.Finished(100, 105, Frames);

        var summary = _recorder.Summary();
        Assert.Equal(1, summary.Callbacks);
        Assert.Equal(0, summary.OverDeadline);
        Assert.Equal(5.0, summary.Duration.MaxMs);
    }

    [Fact]
    public void A_callback_longer_than_the_buffer_period_is_a_miss()
    {
        _recorder.Finished(100, 105, Frames);
        _recorder.Finished(200, 221, Frames);
        _recorder.Finished(300, 319, Frames);

        var summary = _recorder.Summary();
        Assert.Equal(3, summary.Callbacks);
        Assert.Equal(1, summary.OverDeadline);
        Assert.Equal(21.0, summary.Duration.MaxMs);
    }

    [Fact]
    public void The_deadline_is_the_period_of_the_latest_buffer()
    {
        _recorder.Finished(100, 105, Frames);
        _recorder.Finished(200, 205, 480);

        Assert.Equal(10.0, _recorder.Summary().DeadlineMs, 6);
    }

    [Fact]
    public void A_callback_that_fills_no_frames_has_no_deadline_to_miss()
    {
        _recorder.Finished(100, 500, 0);

        var summary = _recorder.Summary();
        Assert.Equal(1, summary.Callbacks);
        Assert.Equal(0, summary.OverDeadline);
        Assert.Equal(0, summary.DeadlineMs);
    }

    [Fact]
    public void The_first_callback_has_no_gap_to_measure()
    {
        _recorder.Arrived(1000, Frames);

        Assert.Equal(0, _recorder.Summary().Gaps.Count);
    }

    [Fact]
    public void A_gap_is_the_time_between_two_callback_starts()
    {
        _recorder.Arrived(1000, Frames);
        _recorder.Arrived(1020, Frames);
        _recorder.Arrived(1041, Frames);

        var gaps = _recorder.Summary().Gaps;
        Assert.Equal(2, gaps.Count);
        Assert.Equal(21.0, gaps.MaxMs);
        Assert.Equal(0, gaps.Misses);
    }

    [Fact]
    public void A_gap_of_more_than_three_buffers_is_a_late_wake_up()
    {
        _recorder.Arrived(1000, Frames);
        _recorder.Arrived(1059, Frames);
        _recorder.Arrived(1120, Frames);

        var summary = _recorder.Summary();
        Assert.Equal(1, summary.LateCallbacks);
        Assert.Equal(61.0, summary.MaxGapMs);
    }

    [Fact]
    public void A_clock_that_starts_at_zero_still_has_a_first_callback()
    {
        _recorder.Arrived(0, Frames);
        _recorder.Arrived(20, Frames);

        Assert.Equal(1, _recorder.Summary().Gaps.Count);
    }
}
