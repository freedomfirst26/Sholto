using Sholto.App.Analysis.Analyzers.Waveform;

namespace Sholto.App.Audio.Tests;

public class WaveformDetailOptionsTests
{
    [Fact]
    public void Defaults_are_150_columns_a_second_and_the_planned_releases()
    {
        var options = new WaveformDetailOptions();

        Assert.Equal(320, options.SamplesPerColumn);
        Assert.Equal(25f, options.LowReleaseMs);
        Assert.Equal(12f, options.MidReleaseMs);
        Assert.Equal(6f, options.HighReleaseMs);
    }
}
