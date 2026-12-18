using Sholto.App.Audio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests;

/// <summary>Changing the roll's Beats while it is held retimes the running roll at once, with no release and re-press.</summary>
public class BeatRepeatLiveBeatsTests
{
    private const int Rate = 48000;
    private static readonly AudioFormat Format = new() { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };

    [Fact]
    public void Changing_Beats_while_the_roll_is_held_repeats_at_the_new_length()
    {
        var roll = (DeckEffect)new DeckEffectFactory(new TempoMath()).Chain
            .Select(f => f(null!, Format)).Single(m => m is BeatRepeatEffect);
        int Period(double beats) => (int)Math.Round(beats * (60.0 / DeckMixer.DefaultBpm) * Rate);

        long next = 0;
        float[] Render(int frames)
        {
            var buffer = new float[frames * 2];
            for (int i = 0; i < frames; i++) buffer[i * 2] = buffer[i * 2 + 1] = next++ * 0.0001f;
            roll.Process(buffer, 2);
            return buffer.Where((_, i) => i % 2 == 0).ToArray();
        }

        roll.SetParam(1, 1.0);
        roll.SetParam(0, 1);
        Render(Rate * 2);                 // held long enough to be fully wet

        roll.SetParam(1, 0.25);           // the arrow press, roll still held
        int shorter = Period(0.25);
        Render(shorter * 2);              // let the retimed capture finish
        var wet = Render(shorter * 3);

        for (int i = shorter; i < wet.Length; i++)
            Assert.Equal(wet[i - shorter], wet[i], 3);
    }
}
