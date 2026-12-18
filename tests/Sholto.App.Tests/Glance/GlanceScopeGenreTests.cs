using Sholto.App.Glance;
using Sholto.App.Library.Crates;
using Sholto.Data;

namespace Sholto.App.Tests.Glance;

/// <summary>A genre chip narrows the scope to that genre; genre counts come from the catalogue rows.</summary>
public class GlanceScopeGenreTests
{
    private static readonly CrateMembership NoCrates = new(new Dictionary<int, IReadOnlySet<Guid>>(), null);

    private static TrackSummary Row(string name, string genre, params string[] tags) =>
        new($"/m/{name}.mp3", name, "Art", TimeSpan.FromMinutes(3)) { TrackId = Guid.NewGuid(), Genre = genre, Tags = tags };

    [Fact]
    public void A_genre_chip_keeps_only_that_genre_ignoring_case()
    {
        var dnb = Row("a", "Drum & Bass");
        var house = Row("b", "House");
        var none = Row("c", "");

        var result = new GlanceScope().Apply([dnb, house, none], NoCrates, [], [], ["drum & bass"]);

        Assert.Equal([dnb], result.Rows);
    }

    [Fact]
    public void A_genre_and_a_tag_are_anded()
    {
        var both = Row("a", "House", "Funk");
        var genreOnly = Row("b", "House");
        var tagOnly = Row("c", "Disco", "Funk");

        var result = new GlanceScope().Apply([both, genreOnly, tagOnly], NoCrates, [], ["Funk"], ["House"]);

        Assert.Equal([both], result.Rows);
    }

    [Fact]
    public void Genre_counts_with_no_chips_equal_the_catalogue_and_skip_empty_genres()
    {
        var rows = new[] { Row("a", "House"), Row("b", "house"), Row("c", "Disco"), Row("d", "") };

        var result = new GlanceScope().Apply(rows, NoCrates, [], [], []);

        Assert.Equal(2, result.GenreCounts!["House"]);
        Assert.Equal(1, result.GenreCounts["Disco"]);
        Assert.Equal(2, result.GenreCounts.Count);
    }
}
