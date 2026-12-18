namespace Sholto.App.Audio.Tests;

public class AudioTimingOptionsTests
{
    [Fact]
    public void Defaults_to_on() => Assert.True(new AudioTimingOptions().Enabled);

    [Fact]
    public void Reports_every_minute_and_calls_two_buffers_late()
    {
        var options = new AudioTimingOptions();
        Assert.Equal(TimeSpan.FromSeconds(60), options.ReportInterval);
        Assert.Equal(3.0, options.LateGapBufferMultiple);
    }
}
