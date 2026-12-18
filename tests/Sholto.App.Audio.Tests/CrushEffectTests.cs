using Sholto.App.Audio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests;

public sealed class CrushEffectTests
{
    private const int Rate = 48000;
    private static readonly AudioFormat Format = new() { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };

    private static CrushEffect New() => new(null!, Format, new EffectOutputStage(Format));

    private static float Tone(int frame) => 0.5f * MathF.Sin(2f * MathF.PI * 440f * frame / Rate);

    private static float[] Run(CrushEffect effect, int frames, ref int cursor)
    {
        var result = new float[frames * 2];
        var buf = new float[128];
        for (int done = 0; done < frames; done += 64)
        {
            for (int i = 0; i < 64 && done + i < frames; i++) { float s = Tone(cursor + done + i); buf[i * 2] = s; buf[i * 2 + 1] = s; }
            effect.Process(buf, 2);
            Array.Copy(buf, 0, result, done * 2, Math.Min(64, frames - done) * 2);
        }
        cursor += frames;
        return result;
    }

    [Fact]
    public void Disengaged_leaves_the_signal_untouched()
    {
        var effect = New();
        int cursor = 0;
        var o = Run(effect, 4800, ref cursor);
        for (int i = 0; i < 4800; i++) Assert.Equal(Tone(i), o[i * 2]);
    }

    [Fact]
    public void Engaged_at_full_amount_has_few_levels_and_holds_samples()
    {
        var effect = New();
        effect.SetParam(1, 1.0);
        effect.SetParam(0, 1);
        int cursor = 0;
        Run(effect, Rate / 2, ref cursor); // let the engage ramp and the amount smoothing settle
        var o = Run(effect, 4800, ref cursor);
        var levels = new HashSet<float>();
        int repeats = 0;
        for (int i = 0; i < 4800; i++)
        {
            levels.Add(MathF.Round(o[i * 2], 4));
            if (i > 0 && o[i * 2] == o[(i - 1) * 2]) repeats++;
        }
        Assert.True(levels.Count <= 9, $"{levels.Count} levels: {string.Join(',', levels.OrderBy(x => x))}"); // 3 bits: at most 2^3 + 1 over a +-0.5 tone
        Assert.True(repeats > 4800 * 0.8, $"{repeats} repeated samples"); // 16x hold repeats ~15 of 16
    }

    [Theory]
    [InlineData(CrushEffect.DefaultAmount)]
    [InlineData(0.0)]
    public void Engaged_is_clearly_audible_and_never_louder_than_the_input(double amount)
    {
        var effect = New();
        effect.SetParam(1, amount);
        effect.SetParam(0, 1);
        int cursor = 0;
        Run(effect, Rate / 2, ref cursor); // settle
        int start = cursor;
        var o = Run(effect, Rate, ref cursor);
        double err = 0, dry = 0, outPeak = 0, inPeak = 0;
        for (int i = 0; i < Rate; i++)
        {
            float x = Tone(start + i);
            err += (o[i * 2] - x) * (o[i * 2] - x);
            dry += x * x;
            outPeak = Math.Max(outPeak, Math.Abs(o[i * 2]));
            inPeak = Math.Max(inPeak, Math.Abs(x));
        }
        double errDb = 10 * Math.Log10(err / dry);
        Assert.True(errDb > -20, $"error only {errDb:F1} dB relative to dry");
        Assert.True(outPeak <= inPeak + 1e-6, $"peak {outPeak} above input peak {inPeak}");
    }

    private static float MaxJump(float[] o, int frames)
    {
        float max = 0;
        for (int i = 1; i < frames; i++) max = MathF.Max(max, MathF.Abs(o[i * 2] - o[(i - 1) * 2]));
        return max;
    }

    [Fact]
    public void Engage_and_release_do_not_click()
    {
        var effect = New();
        effect.SetParam(1, 1.0);
        int cursor = 0;
        Run(effect, 2432, ref cursor);
        effect.SetParam(0, 1);
        var on = Run(effect, 2432, ref cursor);
        var steady = Run(effect, 2432, ref cursor);
        effect.SetParam(0, 0);
        var off = Run(effect, 2432, ref cursor);
        // The crushed signal's own hold steps set the largest jump; the engage and release ramps add none.
        float ceiling = MaxJump(steady, 2432) * 1.05f + 0.05f; // + the dry tone's own slope (~0.03/sample) mixed in mid-ramp
        Assert.True(MaxJump(on, 2432) <= ceiling, $"click on engage: {MaxJump(on, 2432)} vs ceiling {ceiling}");
        Assert.True(MaxJump(off, 2432) <= ceiling, "click on release");
        // And it settles back to the clean tone.
        var clean = Run(effect, 1280, ref cursor);
        for (int i = 960; i < 1280; i++) Assert.Equal(Tone(cursor - 1280 + i), clean[i * 2], 3);
    }

    [Fact]
    public void Process_does_not_allocate()
    {
        var effect = New();
        effect.SetParam(0, 1);
        var buf = new float[2048];
        effect.Process(buf, 2);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) effect.Process(buf, 2);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
