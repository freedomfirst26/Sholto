using Sholto.App.Audio.Scheduling;

namespace Sholto.App.Audio.Tests.Scheduling;

public class AudioPriorityOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var options = new AudioPriorityOptions();
        Assert.True(options.Enabled);
        Assert.Equal(20, options.RealtimePriority);
        Assert.Equal(-15, options.FallbackNice);
        Assert.Equal(200_000, options.RtTimeLimitMicroseconds);
        Assert.Equal("Pro Audio", options.MmcssTask);
    }
}
