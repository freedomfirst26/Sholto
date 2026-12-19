namespace Sholto.App.Audio.Tests;

public class AudioTimingOptionsTests
{
    [Fact]
    public void Defaults_to_on() => Assert.True(new AudioTimingOptions().Enabled);

    [Fact]
    public void Reports_every_minute_and_calls_three_buffers_late()
    {
        var options = new AudioTimingOptions();
        Assert.Equal(TimeSpan.FromSeconds(60), options.ReportInterval);
        Assert.Equal(3.0, options.LateGapBufferMultiple);
    }

    [Fact]
    public void Histogram_buckets_are_a_quarter_millisecond_to_50_ms_for_callbacks_and_100_ms_for_gaps()
    {
        var options = new AudioTimingOptions();
        Assert.Equal(0.25, options.BucketWidthMs);
        Assert.Equal(200, options.CallbackBucketCount);
        Assert.Equal(400, options.GapBucketCount);
    }
}
