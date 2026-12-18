using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Analysis.Tests;

public class BeatFitOptionsDefaultsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var o = new BeatFitOptions();

        Assert.Equal(8, o.MinBeats);
        Assert.Equal(32, o.WindowBeats);
        Assert.Equal(16, o.WindowStep);
        Assert.Equal(0.015, o.CleanWindowGapSdSec);
        Assert.Equal(0.02, o.SearchSpan);
        Assert.Equal(0.002, o.SearchStepBpm);
        Assert.Equal(0.04, o.InlierToleranceSec);
        Assert.Equal(3, o.Refits);
    }
}
