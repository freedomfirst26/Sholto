using SoundFlow.Backends.MiniAudio.Enums;

namespace Sholto.App.Audio.Tests;

public class AudioOutputOptionsTests
{
    [Fact]
    public void Defaults_are_todays_device_buffer()
    {
        var options = new AudioOutputOptions();
        Assert.Equal(20, options.PeriodMs);
        Assert.Equal(3, options.Periods);
        Assert.Equal(ShareMode.Shared, options.ShareMode);
    }
}
