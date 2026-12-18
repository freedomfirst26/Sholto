using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Processing;
using Sholto.Data;

namespace Sholto.App.Audio.Tests;

public class StemsStatusFactoryTests
{
    private readonly StemsStatusFactory _factory = new();

    [Fact]
    public void A_step_that_has_not_started_is_queued() =>
        Assert.Equal(new StemsStatus(StemsState.Queued), _factory.Create(AnalysisState.NotStarted, 0, null));

    [Fact]
    public void Running_with_the_waiting_message_is_queued() =>
        Assert.Equal(new StemsStatus(StemsState.Queued),
            _factory.Create(AnalysisState.Running, 0, AnalysisSteps.StemsWaitingMessage));

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(0.04, 0)]
    [InlineData(0.37, 35)]
    [InlineData(0.999, 95)]
    [InlineData(1.0, 100)]
    [InlineData(7.0, 100)]
    public void Running_is_separating_in_steps_of_five_percent(double progress, int percent) =>
        Assert.Equal(new StemsStatus(StemsState.Separating, percent),
            _factory.Create(AnalysisState.Running, progress, "sholto-stems: 37%"));

    [Fact]
    public void Running_with_the_loading_message_is_loading() =>
        Assert.Equal(new StemsStatus(StemsState.Loading),
            _factory.Create(AnalysisState.Running, 1.0, AnalysisSteps.StemsLoadingMessage));

    [Fact]
    public void Complete_is_still_loading_until_the_deck_applies_the_stems() =>
        Assert.Equal(new StemsStatus(StemsState.Loading), _factory.Create(AnalysisState.Complete, 1.0, "ok"));

    [Fact]
    public void Failed_carries_the_reason() =>
        Assert.Equal(new StemsStatus(StemsState.Failed, 0, "boom"), _factory.Create(AnalysisState.Failed, 0.5, "boom"));
}
