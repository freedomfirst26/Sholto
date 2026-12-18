using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Analysis.Tests;

public class GridHealthOptionsDefaultsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var o = new GridHealthOptions();

        Assert.Equal(0.04, o.InlierToleranceSec);
        Assert.Equal(0.8, o.GoodInlierFraction);
        Assert.Equal(0.5, o.PoorInlierFraction);
        Assert.Equal(5, o.MaxSlopeMsPerMin);
        Assert.Equal(20, o.MaxWorstSegmentMs);
        Assert.Equal(16, o.SegmentBars);
        Assert.Equal(4, o.SegmentStepBars);
        Assert.Equal(16, o.MinSegmentBeats);
    }
}
