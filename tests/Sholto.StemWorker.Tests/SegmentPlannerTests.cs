using Sholto.StemWorker.Dsp;
using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Tests;

public sealed class SegmentPlannerTests
{
    private readonly SegmentPlanner _planner = new();

    [Fact]
    public void A_track_shorter_than_one_segment_is_one_segment_read_from_the_shift_offset_minus_half_the_padding()
    {
        var plan = _planner.Plan(100_000, 11_025);

        Assert.Equal(100_000 + 22_050 - 11_025, plan.ShiftedLength);
        var segment = Assert.Single(plan.Segments);
        Assert.Equal(0, segment.Start);
        Assert.Equal(plan.ShiftedLength, segment.ChunkLength);
        int delta = HtdemucsShape.Segment - plan.ShiftedLength;
        Assert.Equal(11_025 - delta / 2, segment.ReadStart);
        Assert.Equal(delta / 2, segment.Trim);
    }

    [Fact]
    public void A_shifted_signal_of_exactly_one_segment_is_one_full_segment_then_a_short_overlap_tail()
    {
        // Like demucs's range(0, length, stride): a start before the end of the shifted signal gets a segment, so a
        // signal exactly one segment long also gets a second one at the stride, holding the last quarter.
        int length = HtdemucsShape.Segment - 22_050 + 11_025;

        var plan = _planner.Plan(length, 11_025);

        Assert.Equal(2, plan.Segments.Count);
        var segment = plan.Segments[0];
        Assert.Equal(HtdemucsShape.Segment, segment.ChunkLength);
        Assert.Equal(11_025, segment.ReadStart);
        Assert.Equal(0, segment.Trim);
        Assert.Equal(HtdemucsShape.Segment - HtdemucsShape.Stride, plan.Segments[1].ChunkLength);
    }

    [Fact]
    public void A_241_second_track_takes_42_segments_a_stride_apart_and_the_last_is_short()
    {
        int length = 241 * 44_100;

        var plan = _planner.Plan(length, 11_025);

        Assert.Equal(42, plan.Segments.Count);
        for (int i = 0; i < plan.Segments.Count; i++) Assert.Equal(i * HtdemucsShape.Stride, plan.Segments[i].Start);
        var last = plan.Segments[^1];
        Assert.Equal(plan.ShiftedLength - last.Start, last.ChunkLength);
        Assert.InRange(last.ChunkLength, 1, HtdemucsShape.Segment);
        // A segment is full unless it reaches the end of the shifted signal: the last two both do, as the stride is under a segment.
        Assert.All(plan.Segments, s => Assert.Equal(Math.Min(plan.ShiftedLength - s.Start, HtdemucsShape.Segment), s.ChunkLength));
    }

    [Fact]
    public void The_stride_is_three_quarters_of_a_segment()
    {
        Assert.Equal(257_985, HtdemucsShape.Stride);
        Assert.Equal(343_980, HtdemucsShape.Segment);
        Assert.Equal(22_050, HtdemucsShape.MaxShift);
    }

    [Fact]
    public void The_overlap_weight_is_triangular_with_a_maximum_of_one()
    {
        var w = _planner.Weights;

        Assert.Equal(HtdemucsShape.Segment, w.Length);
        Assert.Equal(1f, w.Max());
        Assert.Equal(1f / (HtdemucsShape.Segment / 2), w[0], 6);
        Assert.Equal(1f / (HtdemucsShape.Segment / 2), w[^1], 6);
    }

    [Fact]
    public void A_shift_beyond_half_a_second_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _planner.Plan(1000, 22_051));
    }
}
