using Sholto.App.Decks;

namespace Sholto.App.Tests;

/// <summary>The cue-point options keep their documented defaults.</summary>
public class CuePointOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var options = new CuePointOptions();

        Assert.True(options.SnapToBeat);
        Assert.Equal(0.03, options.AtCueToleranceSec);
        Assert.Equal(300, options.BlinkHalfPeriodMs);
    }
}
