using Microsoft.Extensions.Options;
using Sholto.Interface.Bench.Phrases;

namespace Sholto.Interface.Bench.Tests.Phrases;

public sealed class PhraseMetricsCalculatorTests
{
    private readonly PhraseMetricsCalculator _calculator = new(new PhraseBoundaryMatcher(), Options.Create(new PhraseMetricsOptions()));

    private PhraseLabelRow Row(int? error) => new(0, 0, error, error, null, null);

    private PhraseBoundary Boundary(double sec, int? snap = null) => new(0, sec, null, snap, null);

    private PhraseTrackResult Track(double[] labels, PhraseLabelRow[] rows, PhraseBoundary[] boundaries) =>
        new("t", labels, rows, boundaries, []);

    [Fact]
    public void HitRatesCountPairsWithinEachTolerance()
    {
        var track = Track([10.0, 20.0], [], [Boundary(10.3), Boundary(22.0)]);

        var metrics = _calculator.Compute([track]);

        Assert.Equal(new PhraseHitRate(1, 2, 2), metrics.Tight);
        Assert.Equal(new PhraseHitRate(2, 2, 2), metrics.Loose);
        Assert.Equal(0.5, metrics.Tight.Precision);
        Assert.Equal(0.5, metrics.Tight.Recall);
        Assert.Equal(0.5, metrics.Tight.F);
        Assert.Equal(1.0, metrics.Loose.F);
    }

    [Fact]
    public void FIsZeroWhenNothingMatches()
    {
        Assert.Equal(0, new PhraseHitRate(0, 3, 4).F);
        Assert.Equal(0, new PhraseHitRate(0, 0, 0).F);
    }

    [Fact]
    public void BarErrorsFillTheSignedHistogramTheExactAndOneBarRatesAndTheOverflow()
    {
        var rows = new[] { Row(0), Row(4), Row(-4), Row(1), Row(null), Row(12), Row(-8), Row(8) };
        var track = Track([0, 0, 0, 0, 0, 0, 0, 0], rows, []);

        var metrics = _calculator.Compute([track]);

        Assert.Equal(1, metrics.ExactBars);
        Assert.Equal(2, metrics.WithinOneBar);
        Assert.Equal(1, metrics.NoDetection);
        Assert.Equal(1, metrics.BarErrorOutOfRange);
        Assert.Equal(17, metrics.BarErrorHistogram.Count);
        Assert.Equal(1, metrics.BarErrorHistogram[8 + 4]);
        Assert.Equal(1, metrics.BarErrorHistogram[8 - 4]);
        Assert.Equal(1, metrics.BarErrorHistogram[0]);
        Assert.Equal(1, metrics.BarErrorHistogram[16]);
        Assert.Equal(1.0 / 8, metrics.ExactRate);
        Assert.Equal(2.0 / 8, metrics.WithinOneRate);
    }

    [Fact]
    public void PhaseErrorIsTheBarErrorModuloEightWithNegativesWrapped()
    {
        var rows = new[] { Row(0), Row(4), Row(-4), Row(12), Row(1), Row(-1), Row(null) };
        var track = Track([0, 0, 0, 0, 0, 0, 0], rows, []);

        var phase = _calculator.Compute([track]).PhaseErrorHistogram;

        Assert.Equal(new[] { 1, 1, 0, 0, 3, 0, 0, 1 }, phase.ToArray());
    }

    [Fact]
    public void TheWarningMetricCountsVisibleBoundariesThreeOrMoreBarsFromTheirChange()
    {
        var boundaries = new[] { Boundary(0, 0), Boundary(1, 3), Boundary(2, -4), Boundary(3, 2), Boundary(4) };
        var track = Track([], [], boundaries);

        var metrics = _calculator.Compute([track]);

        Assert.Equal(4, metrics.VisibleBoundaries);
        Assert.Equal(2, metrics.WarningBoundaries);
        Assert.Equal(0.5, metrics.WarningShare);
    }

    [Fact]
    public void ResultsAreAddedUpAcrossTracks()
    {
        var a = Track([10.0], [Row(0)], [Boundary(10.0)]);
        var b = Track([20.0, 30.0], [Row(4), Row(null)], [Boundary(20.2)]);

        var metrics = _calculator.Compute([a, b]);

        Assert.Equal(2, metrics.Tracks);
        Assert.Equal(3, metrics.Labels);
        Assert.Equal(2, metrics.Detections);
        Assert.Equal(2, metrics.Tight.Matched);
    }

    [Fact]
    public void NoTracksGivesZeroRatesNotNaN()
    {
        var metrics = _calculator.Compute([]);

        Assert.Equal(0, metrics.ExactRate);
        Assert.Equal(0, metrics.WarningShare);
        Assert.Equal(0, metrics.Tight.F);
    }
}
