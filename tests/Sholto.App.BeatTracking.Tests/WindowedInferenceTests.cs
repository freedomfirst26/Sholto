using Sholto.App.BeatTracking.Tracking;

namespace Sholto.App.BeatTracking.Tests;

public sealed class WindowedInferenceTests
{
    private readonly WindowedInference _windows = new();

    [Theory]
    [InlineData(1000, new[] { -6 })]
    [InlineData(1490, new[] { -6, -4 })]
    [InlineData(1493, new[] { -6, -1 })]
    [InlineData(1494, new[] { -6, 0 })]
    [InlineData(3000, new[] { -6, 1482, 1506 })]
    public void Window_starts_follow_the_stride_and_end_alignment(int frames, int[] expected) =>
        Assert.Equal(expected, _windows.WindowStarts(frames));

    [Fact]
    public void A_long_track_ends_with_a_window_aligned_to_its_end()
    {
        var starts = _windows.WindowStarts(18961);
        Assert.Equal(-6, starts[0]);
        Assert.Equal(1482, starts[1]);
        Assert.Equal(18961 - 1494, starts[^1]);
        Assert.Equal(starts.Distinct().Count(), starts.Count);
    }
}
