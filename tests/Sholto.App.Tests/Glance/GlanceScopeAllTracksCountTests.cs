using Sholto.App.Glance;
using Sholto.App.Library.Crates;
using Sholto.Data;

namespace Sholto.App.Tests.Glance;

/// <summary>All Tracks keeps its count when a chip is on, though the membership leaves it out.</summary>
public class GlanceScopeAllTracksCountTests
{
    private const int AllTracksId = 4;
    private const int PeakId = 7;

    private static readonly TrackSummary A = Row("a");
    private static readonly TrackSummary B = Row("b");
    private static readonly TrackSummary C = Row("c");

    private static TrackSummary Row(string name) =>
        new($"/m/{name}.mp3", name, "Art", TimeSpan.FromMinutes(3)) { TrackId = Guid.NewGuid() };

    private static CrateMembership Membership() => new(
        new Dictionary<int, IReadOnlySet<Guid>> { [PeakId] = new HashSet<Guid> { A.TrackId, B.TrackId } },
        AllTracksId);

    [Fact]
    public void AllTracksChipKeepsItsCount()
    {
        var result = new GlanceScope().Apply([A, B, C], Membership(), [AllTracksId], [], []);

        Assert.Equal(3, result.Rows.Count);
        Assert.Equal(result.Rows.Count, result.CrateCounts![AllTracksId]);
    }

    [Fact]
    public void OtherCrateChipKeepsAllTracksCount()
    {
        var result = new GlanceScope().Apply([A, B, C], Membership(), [PeakId], [], []);

        Assert.Equal(2, result.Rows.Count);
        Assert.Equal(result.Rows.Count, result.CrateCounts![AllTracksId]);
    }
}
