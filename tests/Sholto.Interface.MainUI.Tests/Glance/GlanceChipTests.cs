using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Interface.MainUI.Tests.Glance;

/// <summary>Chips: crates and tags the person stacks in the search box, ANDed, from the rail.</summary>
public class GlanceChipTests
{
    private readonly GlanceRig _rig = new();
    private GlanceViewModel Glance => _rig.Glance;

    private static readonly TrackSummary Alpha = GlanceRig.Track("Alpha");
    private static readonly TrackSummary Bravo = GlanceRig.Track("Bravo");
    private static readonly CrateRef Peak = new(7, "Peak time", 12);
    private static readonly CrateRef Warm = new(8, "Warm up", 9);
    private static readonly TagHit Vocal = new("Vocal", 30);

    public GlanceChipTests()
    {
        _rig.Show(Alpha, Bravo);
        _rig.Crates.AddRange([Peak, Warm]);
        _rig.Tags.Add(Vocal);
        _rig.AttachDatabase();
        Glance.Open();
        Glance.ToggleZone();
    }

    private void Pick(object wanted)
    {
        Assert.Equal(GlanceZone.Rail, Glance.Zone);
        var target = Glance.RailItems.ToList().FindIndex(i => i switch
        {
            GlanceRailCrate c => wanted is CrateRef w && w.Id == c.Id,
            GlanceRailTag t => wanted is TagHit g && g.Name == t.Name,
            _ => false,
        });
        Assert.True(target >= 0);
        while (Glance.RailIndex < target) Glance.Move(1);
        while (Glance.RailIndex > target) Glance.Move(-1);
    }

    private GlanceRailCrate CrateItem(int id) => Glance.RailItems.OfType<GlanceRailCrate>().Single(c => c.Id == id);

    [Fact]
    public void Activating_a_crate_adds_a_chip_ranks_with_it_and_stays_open()
    {
        Pick(Peak);

        Glance.ActivateRailItem();

        Assert.Equal([new GlanceChip(GlanceChipKind.Crate, 7, "Peak time")], Glance.Chips);
        Assert.Equal([7], _rig.Ranker.Asked[^1].CrateIds);
        Assert.Empty(_rig.Ranker.Asked[^1].Tags);
        Assert.True(Glance.IsOpen);
        Assert.True(CrateItem(7).IsActive);
    }

    [Fact]
    public void Activating_a_different_item_replaces_the_chip_and_activating_the_active_item_removes_it()
    {
        Pick(Peak);
        Glance.ActivateRailItem();
        Pick(Vocal);
        Glance.ActivateRailItem();

        Assert.Empty(_rig.Ranker.Asked[^1].CrateIds);
        Assert.Equal(["Vocal"], _rig.Ranker.Asked[^1].Tags);
        Assert.Equal([new GlanceChip(GlanceChipKind.Tag, 0, "Vocal")], Glance.Chips);

        Pick(Vocal);
        Glance.ActivateRailItem();

        Assert.Empty(Glance.Chips);
        Assert.Empty(_rig.Ranker.Asked[^1].Tags);
        Assert.Equal(GlanceZone.Rail, Glance.Zone);
    }

    [Fact]
    public void ClearSearch_empties_the_text_and_removes_every_chip_and_stays_open()
    {
        Pick(Peak);
        Glance.ActivateRailItem();
        Pick(Vocal);
        Glance.ActivateRailItem();
        Glance.Query = "alp";
        Assert.True(Glance.CanClearSearch);

        Glance.ClearSearch();

        Assert.Equal("", Glance.Query);
        Assert.Empty(Glance.Chips);
        Assert.Empty(_rig.Ranker.Asked[^1].CrateIds);
        Assert.Empty(_rig.Ranker.Asked[^1].Tags);
        Assert.False(Glance.CanClearSearch);
        Assert.True(Glance.IsOpen);
    }

    [Fact]
    public void CanClearSearch_is_false_for_an_empty_box_without_chips_and_true_for_text_alone()
    {
        Assert.False(Glance.CanClearSearch);

        Glance.Query = "alp";
        Assert.True(Glance.CanClearSearch);

        Glance.ClearSearch();
        Assert.Equal("", Glance.Query);
        Assert.False(Glance.CanClearSearch);
    }

    [Fact]
    public void Enter_on_a_rail_crate_toggles_the_chip()
    {
        Pick(Peak);

        Glance.Activate();

        Assert.Single(Glance.Chips);
        Assert.True(Glance.IsOpen);
    }

    private void PickTrackList()
    {
        Assert.Equal(GlanceZone.Rail, Glance.Zone);
        var target = Glance.RailItems.ToList().FindIndex(i => i is GlanceRailTrackList);
        Assert.True(target >= 0);
        while (Glance.RailIndex > target) Glance.Move(-1);
    }

    [Fact]
    public void The_Track_List_is_pinned_above_the_crates_with_its_song_count()
    {
        _rig.Bus.Publish(new TrackListChanged([], 3));

        var pinned = Assert.IsType<GlanceRailTrackList>(Glance.RailItems[0]);
        Assert.Equal(3, pinned.Count);
        Assert.False(pinned.IsActive);
        Assert.IsType<GlanceRailHeader>(Glance.RailItems[1]);
    }

    [Fact]
    public void Activating_the_Track_List_adds_a_chip_that_narrows_the_ranking_and_again_removes_it()
    {
        PickTrackList();

        Glance.ActivateRailItem();

        Assert.Equal([new GlanceChip(GlanceChipKind.TrackList, 0, "Track List")], Glance.Chips);
        Assert.True(_rig.Ranker.Asked[^1].TrackListOnly);
        Assert.True(Assert.IsType<GlanceRailTrackList>(Glance.RailItems[0]).IsActive);

        Glance.ActivateRailItem();

        Assert.Empty(Glance.Chips);
        Assert.False(_rig.Ranker.Asked[^1].TrackListOnly);
    }

    [Fact]
    public void Enter_on_the_pinned_Track_List_toggles_its_chip_like_a_crate()
    {
        PickTrackList();

        Glance.Activate();

        Assert.Single(Glance.Chips);
        Assert.True(Glance.IsOpen);
        Assert.Equal("Remove filter", Glance.ActionText);
    }

    [Fact]
    public void Picking_a_crate_replaces_the_Track_List_chip()
    {
        _rig.Answer = q => Task.FromResult(GlanceRig.Ranked(q.TargetDeck, []));
        PickTrackList();
        Glance.ActivateRailItem();
        Pick(Peak);
        Glance.ActivateRailItem();

        Assert.Equal([7], _rig.Ranker.Asked[^1].CrateIds);
        Assert.False(_rig.Ranker.Asked[^1].TrackListOnly);
        Assert.Equal([new GlanceChip(GlanceChipKind.Crate, 7, "Peak time")], Glance.Chips);
    }

    [Fact]
    public void Backspace_on_an_empty_query_removes_the_last_chip_and_is_refused_without_one()
    {
        Pick(Peak);
        Glance.ActivateRailItem();
        Pick(Vocal);
        Glance.ActivateRailItem();

        Assert.True(Glance.RemoveLastChip());
        Assert.Empty(Glance.Chips);
        Assert.Empty(_rig.Ranker.Asked[^1].Tags);

        Assert.False(Glance.RemoveLastChip());
    }

    [Fact]
    public void Backspace_with_text_in_the_box_leaves_the_chips_to_the_text()
    {
        Pick(Peak);
        Glance.ActivateRailItem();
        Glance.Query = "bsn";

        Assert.False(Glance.RemoveLastChip());
        Assert.Single(Glance.Chips);
    }

    [Fact]
    public void Removing_a_chip_by_its_cross_ranks_without_it()
    {
        Pick(Peak);
        Glance.ActivateRailItem();

        Glance.RemoveChip(Glance.Chips[0]);

        Assert.Empty(Glance.Chips);
        Assert.Empty(_rig.Ranker.Asked[^1].CrateIds);
        Assert.False(CrateItem(7).IsActive);
    }

    [Fact]
    public void Picking_a_crate_clears_plain_typed_text_and_keeps_operators()
    {
        Glance.Query = "peak bpm:128 #vocal key:8A";
        Pick(Peak);

        Glance.ActivateRailItem();

        Assert.Equal("bpm:128 #vocal key:8A", Glance.Query);
        Assert.Equal("bpm:128 #vocal key:8A", _rig.Ranker.Asked[^1].Query);
    }

    [Fact]
    public void Chips_survive_a_close_and_reopen()
    {
        Pick(Peak);
        Glance.ActivateRailItem();
        Glance.Close();

        Glance.Open();

        Assert.Single(Glance.Chips);
        Assert.Equal([7], _rig.Ranker.Asked[^1].CrateIds);
    }

    [Fact]
    public void Rail_counts_follow_the_applied_result_not_the_request()
    {
        var gate = new TaskCompletionSource<RankedTracks>();
        _rig.Answer = _ => gate.Task;
        Pick(Peak);
        Glance.ActivateRailItem();
        Assert.Equal(9, CrateItem(8).Count);

        gate.SetResult(GlanceRig.Ranked(0, [Alpha]) with
        {
            ScopeCount = 12,
            ScopeCrateCounts = new Dictionary<int, int> { [7] = 12, [8] = 0 },
            ScopeTagCounts = new Dictionary<string, int> { ["vocal"] = 4 },
        });

        Assert.Equal(0, CrateItem(8).Count);
        Assert.True(CrateItem(8).IsZero);
        Assert.False(CrateItem(7).IsZero);
        Assert.True(CrateItem(7).IsActive);
        var tag = Glance.RailItems.OfType<GlanceRailTag>().Single();
        Assert.Equal(4, tag.Count);
        Assert.False(tag.IsZero);
        Assert.Equal(12, Glance.ScopeCount);
    }

    [Fact]
    public void Without_chips_the_rail_shows_each_item_s_own_size()
    {
        Assert.Equal(12, CrateItem(7).Count);
        Assert.False(CrateItem(7).IsZero);
        Assert.Equal(30, Glance.RailItems.OfType<GlanceRailTag>().Single().Count);
    }

    [Fact]
    public void Only_the_newest_chip_result_applies()
    {
        var first = new TaskCompletionSource<RankedTracks>();
        var second = new TaskCompletionSource<RankedTracks>();
        var pending = new Queue<TaskCompletionSource<RankedTracks>>([first, second]);
        _rig.Answer = _ => pending.Dequeue().Task;
        Pick(Peak);
        Glance.ActivateRailItem();
        Pick(Vocal);
        Glance.ActivateRailItem();

        second.SetResult(GlanceRig.Ranked(0, [Bravo]));
        first.SetResult(GlanceRig.Ranked(0, [Alpha]));

        Assert.Equal(["Bravo"], Glance.Rows.Select(r => r.Row.Title));
    }

    [Fact]
    public void The_empty_text_names_the_chips_and_the_text_from_the_applied_result()
    {
        Assert.Null(Glance.ScopeEmptyText);
        _rig.Answer = q => Task.FromResult(GlanceRig.Ranked(q.TargetDeck, []));
        Pick(Peak);
        Glance.ActivateRailItem();
        Assert.Equal("No tracks in Peak time", Glance.ScopeEmptyText);

        // A rail click replaces the chip instead of stacking (5adad15), so the tag stands alone.
        Pick(Vocal);
        Glance.ActivateRailItem();
        Assert.Equal("No tracks tagged Vocal", Glance.ScopeEmptyText);

        Glance.Query = "bsn";
        Assert.Equal("No “bsn” tagged Vocal", Glance.ScopeEmptyText);

        Glance.Query = "";
        Pick(Warm);
        Glance.ActivateRailItem();
        Assert.Equal("No tracks in Warm up", Glance.ScopeEmptyText);

        // A typed #tag still stacks onto the crate chip; the text names both.
        Glance.Query = "#vocal";
        Assert.True(Glance.AcceptTagCompletion());
        Assert.Equal("No tracks in Warm up tagged Vocal", Glance.ScopeEmptyText);

        Glance.RemoveLastChip();
        Glance.RemoveLastChip();
        Assert.Null(Glance.ScopeEmptyText);
    }

    [Fact]
    public void The_action_text_says_add_or_remove()
    {
        Pick(Peak);
        Assert.Equal("Add filter", Glance.ActionText);

        Glance.ActivateRailItem();

        Assert.Equal("Remove filter", Glance.ActionText);
    }

    [Fact]
    public void Rows_outside_the_visible_library_still_appear()
    {
        var elsewhere = GlanceRig.Track("Elsewhere");
        _rig.Answer = q => Task.FromResult(GlanceRig.Ranked(q.TargetDeck, [Alpha, elsewhere]));

        Glance.Query = "x";

        Assert.Equal(["Alpha", "Elsewhere"], Glance.Rows.Select(r => r.Row.Title));
    }

    [Fact]
    public void A_row_outside_the_library_follows_its_summary_changes()
    {
        var elsewhere = GlanceRig.Track("Elsewhere", bpm: 120);
        _rig.Answer = q => Task.FromResult(GlanceRig.Ranked(q.TargetDeck, [elsewhere]));
        Glance.Query = "x";
        var row = Glance.Rows[0].Row;

        _rig.Bus.Publish(new TrackSummaryChanged(elsewhere with { Bpm = 126 }));

        Assert.Equal(126, row.Bpm);
        Assert.Same(row, _rig.Library.RowFor(elsewhere));
    }

    [Fact]
    public void Reduced_motion_turns_off_animated_results()
    {
        Assert.True(Glance.AnimateResults);
        Assert.False(new GlanceRig(reducedMotion: true).Glance.AnimateResults);
    }

    [Fact]
    public void A_result_raises_ResultsReplaced()
    {
        var raised = 0;
        Glance.ResultsReplaced += () => raised++;

        Glance.Query = "x";

        Assert.Equal(1, raised);
    }
}
