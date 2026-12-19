using Sholto.Interface.Bench.Phrases;

namespace Sholto.Interface.Bench.Tests.Phrases;

public sealed class PhraseMetricsOptionsDefaultsTests
{
    [Fact]
    public void DefaultsArePinned()
    {
        var options = new PhraseMetricsOptions();

        Assert.Equal(0.5, options.TightToleranceSec);
        Assert.Equal(3.0, options.LooseToleranceSec);
        Assert.Equal(3, options.WarnBars);
        Assert.Equal(8, options.HistogramBars);
        Assert.Equal(8, options.PhraseBars);
    }
}
