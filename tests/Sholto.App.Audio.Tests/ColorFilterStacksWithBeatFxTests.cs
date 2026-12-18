using Sholto.App.Audio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests;

/// <summary>The COLOR filter and a Beat FX work together on one deck: the filter sits after the Beat FX in the deck chain.</summary>
public class ColorFilterStacksWithBeatFxTests
{
    private const int Rate = 48000;
    private static readonly AudioFormat Format = new() { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };

    private static List<DeckEffect> BuildDeckChain() =>
        new DeckEffectFactory(new TempoMath()).DeckChain.Select(f => (DeckEffect)f(null!, Format)).ToList();

    [Fact]
    public void The_color_filter_comes_after_every_beat_fx_in_the_deck_chain()
    {
        var ids = BuildDeckChain().Select(e => e.EffectId).ToList();
        var filter = ids.IndexOf("filter");
        Assert.Equal(ids.Count - 1, filter);
        foreach (var fx in new[] { "echo", "roll", "crush", "trans" })
            Assert.True(ids.IndexOf(fx) is >= 0 and var i && i < filter, fx);
        Assert.True(ids.IndexOf("eq3") < ids.IndexOf("echo"));
    }

    private static float Rms(IReadOnlyList<DeckEffect> chain, double hz)
    {
        var buffer = new float[Rate * 2];
        for (int i = 0; i < Rate; i++)
            buffer[2 * i] = buffer[2 * i + 1] = (float)(0.5 * Math.Sin(2 * Math.PI * hz * i / Rate));
        foreach (var e in chain) e.Process(buffer, 2);
        double sum = 0;
        for (int i = Rate; i < buffer.Length; i++) sum += buffer[i] * buffer[i];
        return (float)Math.Sqrt(sum / (buffer.Length - Rate));
    }

    [Fact]
    public void A_low_pass_still_cuts_highs_while_crush_is_engaged()
    {
        var chain = BuildDeckChain();
        var crush = (CrushEffect)chain.Single(e => e is CrushEffect);
        crush.SetEnabled(true);
        var withoutFilter = Rms(chain, 8000);

        var filtered = BuildDeckChain();
        ((CrushEffect)filtered.Single(e => e is CrushEffect)).SetEnabled(true);
        ((DjFilter)filtered.Single(e => e is DjFilter)).SetPosition(0.1f);
        var withFilter = Rms(filtered, 8000);

        Assert.True(withFilter < withoutFilter * 0.3f, $"{withFilter} vs {withoutFilter}");
    }
}
