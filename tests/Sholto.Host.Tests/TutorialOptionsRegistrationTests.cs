namespace Sholto.Host.Tests;

/// <summary>The tour's options are registered in <see cref="SholtoOptions"/> at their defaults.</summary>
public class TutorialOptionsRegistrationTests
{
    [Fact]
    public void Guide_and_tutorial_options_are_registered_with_their_defaults()
    {
        var options = new SholtoOptions(new RecordingLogFactory());

        Assert.Equal(1100, options.Guide.Value.PulsePeriodMs);
        Assert.Equal(180, options.Guide.Value.FadeMs);
        Assert.True(options.Tutorial.Value.OfferOnFirstRun);
        Assert.Equal(700, options.Tutorial.Value.TryStepAdvanceDelayMs);
    }
}
