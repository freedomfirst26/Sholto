using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests;

public sealed class TrimEffectTests
{
    private static readonly AudioFormat Format = new() { SampleRate = 48000, Channels = 2, Format = SampleFormat.F32 };

    private static DeckEffect NewTrim() =>
        (DeckEffect)new DeckEffectFactory(new TempoMath(), Options.Create(new TrimOptions())).DeckChain[0](null!, Format);

    private static float SettledGain(double position)
    {
        var trim = NewTrim();
        trim.SetParam(TrimEffect.PositionParamId, position);
        var buffer = new float[4800 * 2];
        for (int pass = 0; pass < 4; pass++)
        {
            Array.Fill(buffer, 1f);
            trim.Process(buffer, 2);
        }
        return buffer[^1];
    }

    [Fact]
    public void The_deck_chain_starts_with_trim_and_the_plain_chain_is_unchanged()
    {
        var factory = new DeckEffectFactory(new TempoMath());
        Assert.Equal(factory.Chain.Count + 1, factory.DeckChain.Count);
        Assert.Equal(TrimEffect.EffectKey, ((DeckEffect)factory.DeckChain[0](null!, Format)).EffectId);
        Assert.Equal("eq3", ((DeckEffect)factory.Chain[0](null!, Format)).EffectId);
    }

    [Fact]
    public void Centre_is_unity_and_leaves_the_buffer_untouched()
    {
        var trim = NewTrim();
        var buffer = new float[256];
        Array.Fill(buffer, 0.37f);
        trim.Process(buffer, 2);
        Assert.All(buffer, s => Assert.Equal(0.37f, s));
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.25, 0.5)]
    [InlineData(0.5, 1.0)]
    [InlineData(1.0, 3.98107)]   // +12 dB
    public void Knob_position_maps_to_the_gain(double position, double expected) =>
        Assert.Equal(expected, SettledGain(position), 3);

    [Fact]
    public void Options_default_to_twelve_db_of_boost() => Assert.Equal(12.0, new TrimOptions().MaxDb);
}
