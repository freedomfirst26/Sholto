using Sholto.App.VocalClash;
using Xunit;

namespace Sholto.App.Tests;

public class VocalClashOptionsDefaultsTests
{
    [Fact]
    public void Defaults_are_the_planned_values()
    {
        var o = new VocalClashOptions();

        Assert.Equal(32, o.HorizonBars);
        Assert.Equal(90, o.MaxHorizonSec);
        Assert.Equal(0.5, o.MinClashSec);
        Assert.Equal(0.05, o.AudibleGain);
        Assert.Equal(0.1, o.AudibleVocalLevel);
        Assert.Equal(4, o.SoonBars);
        Assert.Equal(0.05, o.SpanToleranceSec);
        Assert.Equal(256, o.MaxLoopPasses);
    }
}
