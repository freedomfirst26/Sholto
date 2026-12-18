using Sholto.App.Glance;
using Sholto.App.Library.Crates;
using Sholto.Data;

namespace Sholto.App.Tests.Glance;

/// <summary>Rail counts come from the catalogue rows, so an entry whose tracks are not in the catalogue counts zero, as clicking it shows.</summary>
public class GlanceScopeCatalogueCountTests
{
    private const int CrateId = 7;

    [Fact]
    public void With_no_chips_a_tag_and_crate_whose_tracks_are_not_in_the_catalogue_count_zero()
    {
        var here = new TrackSummary("/m/a.mp3", "a", "Art", TimeSpan.FromMinutes(3)) { TrackId = Guid.NewGuid(), Tags = ["Funk"] };
        var membership = new CrateMembership(
            new Dictionary<int, IReadOnlySet<Guid>> { [CrateId] = new HashSet<Guid> { Guid.NewGuid() } }, 4);

        var result = new GlanceScope().Apply([here], membership, [], [], []);

        Assert.Equal(1, result.TagCounts!["funk"]);
        Assert.False(result.TagCounts.ContainsKey("Drum And Bass"));
        Assert.Equal(0, result.CrateCounts![CrateId]);
    }
}
