using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.Tests.WaveformStyles;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The deck view model's vocal-clash state: its own spans, and the Now frame.</summary>
[Collection(DeckViewModelCollection.Name)]
public class DeckViewModelVocalClashTests
{
    private readonly DeckViewModelRig rig = new();

    [Fact]
    public void Own_deck_spans_reach_ClashSpans_and_the_other_decks_do_not()
    {
        var mine = new[] { new VocalClashSpan(20, 25, true) };

        rig.Bus.Publish(new VocalClashSpansChanged(1, [new VocalClashSpan(1, 2, true)]));
        Assert.Empty(rig.Deck.ClashSpans);

        rig.Bus.Publish(new VocalClashSpansChanged(0, mine));

        Assert.Same(mine, rig.Deck.ClashSpans);
        Assert.Contains(nameof(DeckViewModel.ClashSpans), rig.Changed);
    }

    [Fact]
    public void The_Now_state_sets_ClashNow_and_None_clears_it()
    {
        rig.Bus.Publish(new VocalClashWarning(VocalClashState.Now, 0, 0, 3, 0));
        Assert.True(rig.Deck.ClashNow);
        Assert.Contains(nameof(DeckViewModel.ClashNow), rig.Changed);

        rig.Bus.Publish(new VocalClashWarning(VocalClashState.None, 0, 0, 0, 0));
        Assert.False(rig.Deck.ClashNow);
    }

    [Fact]
    public void A_theme_without_a_vocalClash_key_gets_the_default_red()
    {
        var palette = new TestWaveformPalette().Create();

        Assert.Equal(Avalonia.Media.Color.Parse("#FF2D2D"), palette.VocalClash);
    }
}
