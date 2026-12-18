using Sholto.Interface.MainUI.Controls;
using Sholto.Data;

namespace Sholto.Interface.MainUI.Tests;

public class WaveformTimeScaleTests
{
    private readonly WaveformTimeScale _scale = new();

    [Fact]
    public void Without_peaks_there_is_no_position()
    {
        Assert.False(_scale.TryScreenX(10, 800, 0.5, 1, null, null, out _));
    }

    [Fact]
    public void The_playhead_sits_in_the_middle_of_the_waveform()
    {
        // 100 peaks of 1 s each; playhead at 40 % = 40 s. Normal speed: one peak is one pixel.
        var peaks = new WaveformPeaks(new float[100], new float[100], new float[100], new float[100], new float[100], 1000, 1000);

        Assert.True(_scale.TryScreenX(40, 800, 0.4, 1, null, peaks, out var atPlayhead));
        Assert.True(_scale.TryScreenX(30, 800, 0.4, 1, null, peaks, out var tenBack));

        Assert.Equal(400, atPlayhead, 6);
        Assert.Equal(390, tenBack, 6);
    }
}
