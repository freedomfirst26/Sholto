using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Analysis.Tests;

public class GridHealthFactoryTests
{
    private readonly IGridHealthFactory _factory = new GridHealthFactory(Options.Create(new GridHealthOptions()));

    // 120 BPM, 4/4, 120 s long: a beat every 0.5 s.
    private static Beatgrid Grid(double bpm = 120) => new(0, 60.0 / bpm, 4, 120);

    private static double[] Beats(Func<int, double> offsetSec) =>
        Enumerable.Range(0, 240).Select(i => i * 0.5 + offsetSec(i)).ToArray();

    [Fact]
    public void Beats_on_the_grid_are_Good_with_no_slope()
    {
        var health = _factory.Create(Grid(), Beats(_ => 0.004));

        Assert.NotNull(health);
        Assert.Equal(GridVerdict.Good, health!.Verdict);
        Assert.Equal(1.0, health.InlierFraction);
        Assert.InRange(health.SlopeMsPerMin, -0.5, 0.5);
        Assert.InRange(health.ResidualRmsMs, 3.9, 4.1);
    }

    [Fact]
    public void Beats_that_slowly_leave_the_grid_are_Drifting()
    {
        // 10 ms per minute of drift: 0.01 s per 60 s, over 120 s ends 20 ms off.
        var health = _factory.Create(Grid(), Beats(i => i * 0.5 / 60 * 0.010));

        Assert.Equal(GridVerdict.Drifting, health!.Verdict);
        Assert.InRange(health.SlopeMsPerMin, 9, 11);
    }

    [Fact]
    public void A_stretch_off_the_grid_without_a_slope_is_Wandering()
    {
        // 30 ms late from 40 s to 80 s (centred on the track's mean beat time), otherwise exact: inside the 40 ms tolerance, and
        // the slope is zero. A bump off-centre has a slope of exactly the 5 ms/min limit and would read as Drifting.
        var health = _factory.Create(Grid(), Beats(i => i * 0.5 is >= 40 and < 80 ? 0.030 : 0));

        Assert.Equal(GridVerdict.Wandering, health!.Verdict);
        Assert.InRange(Math.Abs(health.WorstSegmentMedianMs), 29, 31);
    }

    [Fact]
    public void Beats_half_a_beat_off_are_Poor()
    {
        var health = _factory.Create(Grid(), Beats(_ => 0.25));

        Assert.Equal(GridVerdict.Poor, health!.Verdict);
    }

    [Fact]
    public void No_beats_or_an_empty_grid_has_no_health()
    {
        Assert.Null(_factory.Create(Grid(), []));
        Assert.Null(_factory.Create(new Beatgrid(0, 0, 4, 120), Beats(_ => 0)));
    }
}
