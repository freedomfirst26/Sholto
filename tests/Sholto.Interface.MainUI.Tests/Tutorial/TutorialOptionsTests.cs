using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>Pins the guide and tour option defaults.</summary>
public class TutorialOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var guide = new GuideOptions();
        var tutorial = new TutorialOptions();

        Assert.Equal(1100, guide.PulsePeriodMs);
        Assert.Equal(180, guide.FadeMs);
        Assert.True(tutorial.OfferOnFirstRun);
        Assert.Equal(700, tutorial.TryStepAdvanceDelayMs);
    }
}
