using Sholto.App.BeatTracking.Tracking;

namespace Sholto.App.BeatTracking.Tests;

public sealed class DownbeatSnapperTests
{
    private readonly DownbeatSnapper _snapper = new();

    [Fact]
    public void Each_downbeat_moves_to_the_nearest_beat_and_duplicates_collapse()
    {
        var beats = new[] { 0.5, 1.0, 1.5, 2.0 };
        Assert.Equal(new[] { 0.5, 2.0 }, _snapper.Snap(beats, new[] { 0.52, 0.48, 2.1 }));
    }

    [Fact]
    public void No_beats_means_no_downbeats() =>
        Assert.Empty(_snapper.Snap(Array.Empty<double>(), new[] { 1.0 }));
}
