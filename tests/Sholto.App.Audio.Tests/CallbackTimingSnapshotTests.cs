namespace Sholto.App.Audio.Tests;

public class CallbackTimingSnapshotTests
{
    [Fact]
    public void An_empty_snapshot_has_zero_percentiles()
    {
        var snapshot = new CallbackTimingSnapshot(0.25, [0, 0, 0], 0, 0);

        Assert.Equal(0, snapshot.Count);
        Assert.Equal(0, snapshot.P50Ms);
        Assert.Equal(0, snapshot.P999Ms);
    }

    [Fact]
    public void A_percentile_is_the_top_edge_of_the_bucket_holding_its_rank()
    {
        // 1000 values: 990 in 0-1 ms, 9 in 1-2 ms, 1 in 3-4 ms.
        var snapshot = new CallbackTimingSnapshot(1.0, [990, 9, 0, 1, 0], 0, 3.5);

        Assert.Equal(1.0, snapshot.P50Ms);
        Assert.Equal(1.0, snapshot.P99Ms);
        Assert.Equal(2.0, snapshot.P999Ms);
        Assert.Equal(3.5, snapshot.PercentileMs(1.0));
    }

    [Fact]
    public void The_top_edge_never_passes_the_maximum()
    {
        var snapshot = new CallbackTimingSnapshot(1.0, [10, 0, 0], 0, 0.4);

        Assert.Equal(0.4, snapshot.P50Ms);
    }

    [Fact]
    public void A_rank_in_the_overflow_bucket_answers_the_maximum()
    {
        // 2 of 1000 values are past the range: the 99.9th percentile is one of them.
        var snapshot = new CallbackTimingSnapshot(1.0, [998, 0, 0, 0, 2], 2, 73.0);

        Assert.Equal(1.0, snapshot.P99Ms);
        Assert.Equal(73.0, snapshot.P999Ms);
    }

    [Fact]
    public void P99_point_9_of_a_thousand_values_is_the_999th_not_the_1000th()
    {
        // 999 fast values and one slow one: the slowest 0.1% is exactly that one, so the 99.9th percentile is still fast.
        var snapshot = new CallbackTimingSnapshot(1.0, [999, 0, 0, 0, 1], 1, 60.0);

        Assert.Equal(1.0, snapshot.P999Ms);
        Assert.Equal(60.0, snapshot.PercentileMs(1.0));
    }

    [Fact]
    public void The_count_is_the_sum_of_the_buckets()
    {
        Assert.Equal(15, new CallbackTimingSnapshot(1.0, [5, 4, 3, 2, 1], 0, 0).Count);
    }
}
