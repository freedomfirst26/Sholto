using Sholto.Interface.Bench.Channels;

namespace Sholto.Interface.Bench.Tests.Channels;

/// <summary>The channel-test tone lands on one interleaved channel only, and its phase runs on across buffers.</summary>
public sealed class ToneFrameWriterTests
{
    [Fact]
    public void Only_the_chosen_channel_carries_the_tone()
    {
        var buffer = new float[4800 * 4];
        new ToneFrameWriter(2, 440, 48000, 0.25f).Write(buffer, 4);

        float peak = 0;
        for (int i = 0; i < buffer.Length; i++)
        {
            if (i % 4 != 2) Assert.Equal(0f, buffer[i]);
            else peak = Math.Max(peak, Math.Abs(buffer[i]));
        }
        Assert.Equal(0.25, peak, 1e-3);
    }

    [Fact]
    public void Phase_carries_across_calls()
    {
        var once = new float[960 * 4];
        new ToneFrameWriter(1, 440, 48000, 0.25f).Write(once, 4);

        var twice = new float[960 * 4];
        var writer = new ToneFrameWriter(1, 440, 48000, 0.25f);
        writer.Write(twice.AsSpan(0, 480 * 4), 4);
        writer.Write(twice.AsSpan(480 * 4), 4);

        Assert.Equal(once, twice);
    }
}
