using Sholto.App.Audio.Output;

namespace Sholto.App.Audio.Tests.Output;

public class ChannelLayoutCheckTests
{
    private static ChannelLayoutReading Check(EndpointFormat? endpoint, int opened) =>
        new ChannelLayoutCheck(new FakeEndpointFormatProbe(endpoint)).Check("DDJ-FLX4", opened);

    [Theory]
    [InlineData(4, 0x107u, 4, ChannelLayoutVerdict.Passthrough)]
    [InlineData(4, 0x33u, 4, ChannelLayoutVerdict.CueLeaksIntoMaster)]
    [InlineData(4, 0x603u, 4, ChannelLayoutVerdict.CueLeaksIntoMaster)]
    [InlineData(4, 0x0u, 4, ChannelLayoutVerdict.Unknown)]
    [InlineData(6, 0x3Fu, 4, ChannelLayoutVerdict.Unknown)]
    [InlineData(2, 0x3u, 2, ChannelLayoutVerdict.NoCueChannels)]
    public void Verdict_follows_the_endpoint_mask(int ch, uint mask, int opened, ChannelLayoutVerdict expected) =>
        Assert.Equal(expected, Check(new EndpointFormat(ch, 48000, mask), opened).Verdict);

    [Fact]
    public void An_endpoint_that_is_not_found_is_unknown()
    {
        var reading = Check(null, 4);
        Assert.Equal(ChannelLayoutVerdict.Unknown, reading.Verdict);
        Assert.Equal("controller endpoint format unknown", reading.Describe());
    }

    [Fact]
    public void A_leak_says_what_to_try() =>
        Assert.Equal("controller endpoint is 4ch mask 0x33: Windows mixes cue into master; try SHOLTO_AUDIO_SHARE_MODE=exclusive",
            Check(new EndpointFormat(4, 48000, 0x33), 4).Describe());

    [Fact]
    public void Passthrough_says_the_channels_map_one_to_one() =>
        Assert.Equal("controller endpoint is 4ch mask 0x107: master and cue map 1:1",
            Check(new EndpointFormat(4, 48000, 0x107), 4).Describe());

    [Fact]
    public void A_known_but_unclear_endpoint_points_at_the_channel_test() =>
        Assert.Equal("controller endpoint is 6ch mask 0x3F: channel layout unknown, run Bench channel-test",
            Check(new EndpointFormat(6, 48000, 0x3F), 4).Describe());

    [Fact]
    public void Fewer_than_four_channels_has_no_cue() =>
        Assert.Equal("controller opened with fewer than 4 channels: no cue output",
            Check(new EndpointFormat(2, 48000, 0x3), 2).Describe());
}
