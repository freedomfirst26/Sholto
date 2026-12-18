using Sholto.App.Audio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests;

/// <summary>The trans beat gate: pass-through while off, a grid-locked 50% gate while on, no clicks at the edges.</summary>
public class TransEffectTests
{
    private const int Rate = 48000;
    private static readonly AudioFormat Format = new() { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };

    private static DeckEffect NewTrans() => (DeckEffect)new DeckEffectFactory(new TempoMath()).Chain
        .Select(f => f(null!, Format)).Single(m => m is TransEffect);

    private static float[] Ones(int frames) => Enumerable.Repeat(1f, frames * 2).ToArray();

    [Fact]
    public void It_is_in_the_chain_with_the_id_and_params_the_pad_and_arrows_use()
    {
        var trans = NewTrans();
        Assert.Equal("trans", trans.EffectId);
        var beats = trans.Params.ToArray().Single(p => p.Id == TransEffect.BeatsParamId);
        Assert.Equal((0.0625, 1.0, 0.25), (beats.Min, beats.Max, beats.Default));
    }

    [Fact]
    public void Off_it_passes_the_signal_through_untouched()
    {
        var trans = NewTrans();
        var buffer = Ones(4800);
        trans.Process(buffer, 2);
        Assert.All(buffer, s => Assert.Equal(1f, s));
    }

    [Fact]
    public void Locked_to_the_grid_it_is_open_for_the_first_half_of_each_cycle_whatever_the_buffer_boundaries()
    {
        var trans = NewTrans();
        var effect = (TransEffect)trans;
        long end = 0;
        effect.AttachClock(() => end, () => 1f);
        effect.SetGrid(0.1, 0.5);   // a beat every 0.5 s starting at 0.1 s
        trans.SetParam(TransEffect.BeatsParamId, 1.0);
        trans.SetParam(TransEffect.EnabledParamId, 1);

        // Settle the enable ramp, then render 2 s in odd-sized buffers and look at the output by time.
        var output = new float[Rate * 2];
        int frame = 0;
        foreach (int size in Enumerable.Repeat(437, Rate * 2 / 437 + 1))
        {
            int n = Math.Min(size, Rate * 2 - frame);
            if (n <= 0) break;
            var buffer = Ones(n);
            end = frame + n;
            trans.Process(buffer, 2);
            for (int i = 0; i < n; i++) output[frame + i] = buffer[i * 2];
            frame += n;
        }

        float At(double sec) => output[(int)(sec * Rate)];
        Assert.Equal(1f, At(0.1 + 0.05));    // just after a beat: open
        Assert.Equal(1f, At(0.1 + 0.2));
        Assert.Equal(0f, At(0.1 + 0.3));     // second half of the beat: cut
        Assert.Equal(0f, At(0.1 + 0.45));
        Assert.Equal(1f, At(0.1 + 0.5 + 0.1)); // next beat: open again
        Assert.Equal(0f, At(0.1 + 1.0 + 0.4));
    }

    [Fact]
    public void Gate_edges_ramp_over_a_few_milliseconds_so_nothing_jumps()
    {
        var trans = NewTrans();
        trans.SetParam(TransEffect.BeatsParamId, 0.0625);
        trans.SetParam(TransEffect.EnabledParamId, 1);
        var buffer = Ones(Rate);
        trans.Process(buffer, 2);

        float maxStep = 0f, min = 1f;
        for (int i = 1; i < Rate; i++)
        {
            maxStep = Math.Max(maxStep, Math.Abs(buffer[i * 2] - buffer[(i - 1) * 2]));
            min = Math.Min(min, buffer[i * 2]);
        }
        Assert.True(maxStep < 0.02f, $"largest sample-to-sample step {maxStep}");
        Assert.Equal(0f, min);   // it does close fully
    }

    [Fact]
    public void Releasing_it_ramps_open_and_settles_to_a_clean_pass_through()
    {
        var trans = NewTrans();
        var effect = (TransEffect)trans;
        long end = 0;
        effect.AttachClock(() => end, () => 1f);
        effect.SetGrid(0, 0.5);
        trans.SetParam(TransEffect.BeatsParamId, 1.0);
        trans.SetParam(TransEffect.EnabledParamId, 1);
        end = Rate * 3 / 10;   // 0.3 s in: inside the closed half
        trans.Process(Ones(Rate * 3 / 10), 2);

        trans.SetParam(TransEffect.EnabledParamId, 0);
        var after = Ones(2400);
        end += 2400;
        trans.Process(after, 2);
        Assert.Equal(1f, after[^2]);
        Assert.Equal(1f, after[^1]);
    }
}
