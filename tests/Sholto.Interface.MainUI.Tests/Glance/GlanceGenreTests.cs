using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Interface.MainUI.Tests.Glance;

/// <summary>Genres in search's side list: listed after the tags with the scope's counts, and a click makes one genre chip
/// that the next ranking carries.</summary>
public class GlanceGenreTests
{
    private readonly GlanceRig _rig = new();
    private GlanceViewModel Glance => _rig.Glance;

    private static readonly TrackSummary Alpha = GlanceRig.Track("Alpha");
    private static readonly TagHit Vocal = new("Vocal", 30);
    private static readonly GenreHit Dnb = new("Drum & Bass", 120);
    private static readonly GenreHit House = new("House", 45);

    public GlanceGenreTests()
    {
        _rig.Show(Alpha);
        _rig.Tags.Add(Vocal);
        _rig.Genres.AddRange([Dnb, House]);
        _rig.AttachDatabase();
        Glance.Open();
        Glance.ToggleZone();
    }

    private void PickGenre(GenreHit wanted)
    {
        var target = Glance.RailItems.ToList().FindIndex(i => i is GlanceRailGenre g && g.Name == wanted.Name);
        Assert.True(target >= 0);
        while (Glance.RailIndex < target) Glance.Move(1);
        while (Glance.RailIndex > target) Glance.Move(-1);
    }

    [Fact]
    public void The_rail_lists_a_GENRES_header_and_the_genres_after_the_tags()
    {
        var items = Glance.RailItems.ToList();

        var header = items.FindIndex(i => i is GlanceRailHeader { Title: "GENRES" });
        Assert.True(header > items.FindIndex(i => i is GlanceRailTag));
        Assert.Equal(["Drum & Bass", "House"], items.OfType<GlanceRailGenre>().Select(g => g.Name).ToArray());
        Assert.Equal(120, items.OfType<GlanceRailGenre>().First().Count);
    }

    [Fact]
    public void With_a_chip_active_the_genre_counts_follow_the_scope_and_an_empty_one_is_zero()
    {
        _rig.Answer = _ => Task.FromResult(GlanceRig.Ranked(0, [Alpha]) with
        {
            ScopeCount = 4,
            ScopeGenreCounts = new Dictionary<string, int> { ["drum & bass"] = 4 },
        });
        PickGenre(House);
        Glance.ActivateRailItem();

        var dnb = Glance.RailItems.OfType<GlanceRailGenre>().Single(g => g.Name == "Drum & Bass");
        var house = Glance.RailItems.OfType<GlanceRailGenre>().Single(g => g.Name == "House");
        Assert.Equal(4, dnb.Count);
        Assert.False(dnb.IsZero);
        Assert.Equal(0, house.Count);
        Assert.True(house.IsActive);
        Assert.False(house.IsZero);
    }

    [Fact]
    public void Activating_a_genre_adds_one_genre_chip_and_the_next_ranking_carries_it()
    {
        PickGenre(Dnb);

        Glance.ActivateRailItem();

        Assert.Equal([new GlanceChip(GlanceChipKind.Genre, 0, "Drum & Bass")], Glance.Chips);
        Assert.Equal(["Drum & Bass"], _rig.Ranker.Asked[^1].Genres);
        Assert.Empty(_rig.Ranker.Asked[^1].Tags);
        Assert.True(Glance.RailItems.OfType<GlanceRailGenre>().Single(g => g.Name == "Drum & Bass").IsActive);
    }
}
