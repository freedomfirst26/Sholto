using NAudio.Wave;
using Sholto.App.Audio.Output;

namespace Sholto.App.Audio.Tests.Output;

public class ChannelMaskReaderTests
{
    private readonly ChannelMaskReader _reader = new();

    [Fact]
    public void Reads_the_extensible_mask() =>
        Assert.Equal(0x33u, _reader.Read(new WaveFormatExtensible(48000, 32, 4, 0x33)));

    [Fact]
    public void A_plain_format_has_no_mask() =>
        Assert.Equal(0u, _reader.Read(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)));

    [Fact]
    public void NAudio_fills_a_zero_mask_with_FL_FR_FC_LFE() =>
        Assert.Equal(0xFu, _reader.Read(new WaveFormatExtensible(48000, 32, 4, 0)));
}
