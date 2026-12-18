using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The sync-strip clash badge: each state's words and severity.</summary>
public class VocalClashViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly VocalClashViewModel _vm;

    public VocalClashViewModelTests() => _vm = new VocalClashViewModel(_bus);

    private void Publish(VocalClashState state, int bars = 0, int beats = 0, int clashBars = 0, int unknownDeck = 0) =>
        _bus.Publish(new VocalClashWarning(state, bars, beats, clashBars, unknownDeck));

    [Fact]
    public void None_is_hidden()
    {
        Publish(VocalClashState.None);

        Assert.False(_vm.IsShown);
    }

    [Fact]
    public void Ahead_is_an_amber_solid_badge_with_the_countdown()
    {
        Publish(VocalClashState.Ahead, bars: 8, clashBars: 4);

        Assert.True(_vm.IsShown);
        Assert.Equal(VocalClashSeverity.Warn, _vm.Severity);
        Assert.False(_vm.IsHollow);
        Assert.False(_vm.IsPulsing);
        Assert.Equal("VOCAL CLASH IN 8 BARS", _vm.Text);
        Assert.Contains("8 bars", _vm.Tooltip);
    }

    [Fact]
    public void Potential_is_hollow_amber_and_says_the_vocal_is_muted()
    {
        Publish(VocalClashState.Potential, bars: 8, clashBars: 2);

        Assert.True(_vm.IsHollow);
        Assert.Equal(VocalClashSeverity.Warn, _vm.Severity);
        Assert.Equal("VOX MUTED · CLASH IN 8 BARS", _vm.Text);
    }

    [Fact]
    public void Soon_is_red_and_pulses_once_a_second_and_uses_beats_under_a_bar()
    {
        Publish(VocalClashState.Soon, bars: 2, clashBars: 4);
        Assert.Equal(VocalClashSeverity.Error, _vm.Severity);
        Assert.True(_vm.IsPulsing);
        Assert.False(_vm.PulseFast);
        Assert.Equal("VOCAL CLASH IN 2 BARS", _vm.Text);

        Publish(VocalClashState.Soon, bars: 1, beats: 3, clashBars: 4);
        Assert.Equal("VOCAL CLASH IN 3 BEATS", _vm.Text);
    }

    [Fact]
    public void Now_is_red_pulses_fast_and_counts_the_bars_left()
    {
        Publish(VocalClashState.Now, clashBars: 6);

        Assert.Equal(VocalClashSeverity.Error, _vm.Severity);
        Assert.True(_vm.PulseFast);
        Assert.Equal("VOCALS CLASHING · 6 BARS", _vm.Text);
    }

    [Fact]
    public void Unknown_is_a_grey_chip_naming_the_deck()
    {
        Publish(VocalClashState.Unknown, unknownDeck: 2);

        Assert.True(_vm.IsShown);
        Assert.True(_vm.IsUnknown);
        Assert.True(_vm.IsHollow);
        Assert.Contains("Deck 2", _vm.Tooltip);
    }

    [Fact]
    public void An_unchanged_warning_raises_no_PropertyChanged()
    {
        Publish(VocalClashState.Ahead, bars: 8, clashBars: 4);
        var raised = 0;
        _vm.PropertyChanged += (_, _) => raised++;

        Publish(VocalClashState.Ahead, bars: 8, clashBars: 4);

        Assert.Equal(0, raised);
    }
}
