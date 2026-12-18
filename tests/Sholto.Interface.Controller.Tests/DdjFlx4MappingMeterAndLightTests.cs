using Sholto.Data;
using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests;

public class DdjFlx4MappingMeterAndLightTests
{
    private readonly DdjFlx4Mapping _mapping = new();

    private byte Meter(int deck, double level) => _mapping.RenderLevelMeter(deck, level)![2];

    [Fact]
    public void The_meter_is_a_cc_2_on_the_decks_channel()
    {
        Assert.Equal(new byte[] { 0xB0, 0x02, 0x00 }, _mapping.RenderLevelMeter(0, 0));
        Assert.Equal(0xB1, _mapping.RenderLevelMeter(1, 0.1)![0]);
    }

    [Fact]
    public void The_meter_is_dark_when_silent_and_climbs_through_green_orange_and_red()
    {
        Assert.Equal(0, Meter(0, 0.0));
        Assert.Equal(0x7F, Meter(0, 1.0));
        Assert.Equal(0x7F, Meter(0, 2.0));
        Assert.InRange(Meter(0, 0.1), 0x26, 0x56);    // -20 dB: green
        Assert.InRange(Meter(0, 0.5), 0x57, 0x76);    // -6 dB: orange
        Assert.InRange(Meter(0, 0.95), 0x77, 0x7F);   // -0.4 dB: red
        Assert.True(Meter(0, 0.2) > Meter(0, 0.1));
    }

    [Fact]
    public void Trim_is_a_cc_on_the_decks_channel()
    {
        var evt = _mapping.Translate(new CcEvent(2, 0x04, 127));
        Assert.Equal(new ControllerEvent.TrimMoved(1, 1.0), evt);
    }

    [Theory]
    [InlineData(LightFunction.Play, 0, new byte[] { 0x90, 0x0B, 0x7F })]
    [InlineData(LightFunction.Play, 1, new byte[] { 0x91, 0x0B, 0x7F })]
    [InlineData(LightFunction.BeatSync, 0, new byte[] { 0x90, 0x58, 0x7F })]
    [InlineData(LightFunction.BeatSync, 1, new byte[] { 0x91, 0x58, 0x7F })]
    [InlineData(LightFunction.LoopIn, 0, new byte[] { 0x90, 0x10, 0x7F })]
    [InlineData(LightFunction.LoopOut, 1, new byte[] { 0x91, 0x11, 0x7F })]
    [InlineData(LightFunction.TrackLoaded, 0, new byte[] { 0x9F, 0x00, 0x7F })]
    [InlineData(LightFunction.TrackLoaded, 1, new byte[] { 0x9F, 0x01, 0x7F })]
    public void Lights_use_the_notes_in_the_midi_list(LightFunction function, int deck, byte[] expected) =>
        Assert.Equal(expected, _mapping.RenderLight(new ControllerLight(deck, function), true));
}
