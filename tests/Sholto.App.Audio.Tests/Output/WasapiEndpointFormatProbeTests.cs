using Sholto.App.Audio.Output;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Audio.Tests.Output;

public class WasapiEndpointFormatProbeTests
{
    [WindowsOnlyFact("WASAPI")]
    public void An_unknown_device_name_is_null() =>
        Assert.Null(new WasapiEndpointFormatProbe(new ChannelMaskReader()).Probe("no such device 7f3a"));

    [Fact]
    public void Off_Windows_every_name_is_null()
    {
        if (OperatingSystem.IsWindows()) return;
        Assert.Null(new WasapiEndpointFormatProbe(new ChannelMaskReader()).Probe("DDJ-FLX4"));
    }
}
