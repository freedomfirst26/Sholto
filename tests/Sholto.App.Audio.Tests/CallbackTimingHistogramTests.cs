namespace Sholto.App.Audio.Tests;

public class CallbackTimingHistogramTests
{
    // Four buckets of 1 ms (0-1, 1-2, 2-3, 3-4) and one overflow bucket for 4 ms and over.
    private readonly CallbackTimingHistogram _histogram = new(1.0, 4);

    [Fact]
    public void A_value_lands_in_the_bucket_whose_range_holds_it()
    {
        _histogram.Record(0.0, false);
        _histogram.Record(0.99, false);
        _histogram.Record(1.0, false);
        _histogram.Record(2.5, false);
        _histogram.Record(3.999, false);

        Assert.Equal(new long[] { 2, 1, 1, 1, 0 }, _histogram.Snapshot().Buckets.ToArray());
    }

    [Fact]
    public void The_quarter_millisecond_edge_belongs_to_the_next_bucket()
    {
        var quarters = new CallbackTimingHistogram(0.25, 200);
        quarters.Record(0.25, false);
        quarters.Record(0.2499, false);

        var buckets = quarters.Snapshot().Buckets;
        Assert.Equal(1, buckets[0]);
        Assert.Equal(1, buckets[1]);
    }

    [Fact]
    public void Values_at_or_past_the_range_go_to_the_overflow_bucket()
    {
        _histogram.Record(4.0, false);
        _histogram.Record(1000.0, false);

        var snapshot = _histogram.Snapshot();
        Assert.Equal(2, snapshot.Buckets[^1]);
        Assert.Equal(5, snapshot.Buckets.Count);
    }

    [Fact]
    public void A_negative_value_counts_in_the_first_bucket()
    {
        _histogram.Record(-3.0, false);

        Assert.Equal(1, _histogram.Snapshot().Buckets[0]);
    }

    [Fact]
    public void Only_values_recorded_as_misses_are_counted_as_misses()
    {
        _histogram.Record(1.0, false);
        _histogram.Record(5.0, true);
        _histogram.Record(2.0, true);

        var snapshot = _histogram.Snapshot();
        Assert.Equal(2, snapshot.Misses);
        Assert.Equal(3, snapshot.Count);
    }

    [Fact]
    public void The_maximum_is_the_largest_value_recorded()
    {
        _histogram.Record(2.5, false);
        _histogram.Record(17.25, false);
        _histogram.Record(3.0, false);

        Assert.Equal(17.25, _histogram.Snapshot().MaxMs);
    }

    [Fact]
    public void A_snapshot_is_a_copy_that_later_values_do_not_change()
    {
        _histogram.Record(0.5, false);
        var before = _histogram.Snapshot();
        _histogram.Record(0.5, false);

        Assert.Equal(1, before.Count);
        Assert.Equal(2, _histogram.Snapshot().Count);
    }

    [Fact]
    public void A_zero_width_or_empty_histogram_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CallbackTimingHistogram(0.0, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CallbackTimingHistogram(1.0, 0));
    }
}
