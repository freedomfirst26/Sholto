using Sholto.App.Audio.Dropouts;

namespace Sholto.App.Audio.Tests.Dropouts;

public class DropoutOptionsTests
{
    [Fact]
    public void Defaults_are_the_documented_values()
    {
        var options = new DropoutOptions();

        Assert.Equal(TimeSpan.FromSeconds(1), options.MergeWindow);
        Assert.Equal(TimeSpan.FromMilliseconds(250), options.LateCallbackPollInterval);
        Assert.True(options.WatchPipeWire);
        Assert.Equal(TimeSpan.FromMilliseconds(500), options.PipeWireLookback);
        Assert.Equal(TimeSpan.FromSeconds(10), options.PipeWireRestartDelay);
        Assert.Equal(TimeSpan.FromSeconds(3), options.OwnStreamSearchInterval);
        Assert.Equal(TimeSpan.FromMilliseconds(250), options.LateCallbackLookback);
        Assert.False(options.ShowStreamXruns);
        Assert.Equal(1, options.MinDeviceXrunsPerBlock);
    }
}
