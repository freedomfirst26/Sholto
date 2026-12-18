using Sholto.Interface.MainUI;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

public class GridFitMarkFactoryTests
{
    private readonly IGridFitMarkFactory _factory = new GridFitMarkFactory();

    // 120 BPM: a beat every 0.5 s, a bar every 2 s, 8 bars.
    private static double[] Beats(Func<int, double> offsetSec) =>
        Enumerable.Range(0, 32).Select(i => i * 0.5 + offsetSec(i)).ToArray();

    [Fact]
    public void Beats_on_the_grid_mark_nothing()
    {
        Assert.Empty(_factory.Create(Beats(_ => 0.004), 0, 2, 8, 0.020));
    }

    [Fact]
    public void A_bar_whose_beats_are_30_ms_late_is_marked_and_its_neighbours_are_not()
    {
        // Beats 8..11 are bar 2 (4 s to 6 s).
        var marks = _factory.Create(Beats(i => i is >= 8 and < 12 ? 0.030 : 0), 0, 2, 8, 0.020);

        Assert.Equal([(4.0, 6.0)], marks);
    }

    [Fact]
    public void No_beats_or_no_grid_marks_nothing()
    {
        Assert.Empty(_factory.Create([], 0, 2, 8, 0.020));
        Assert.Empty(_factory.Create(Beats(_ => 0.5), 0, 0, 8, 0.020));
    }

    [Fact]
    public void Defaults_of_the_deck_view_debug_options_are_pinned()
    {
        var o = new DeckViewOptions();

        Assert.False(o.ShowGridFit);
        Assert.Equal(20, o.GridFitMarkThresholdMs);
    }
}
