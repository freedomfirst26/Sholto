using Sholto.Data;

namespace Sholto.Interface.MainUI.Tests.Glance;

/// <summary>"Add all" sends every shown result to the Track List: in the table's order, skipping what is already there.</summary>
public class GlanceAddAllTests
{
    private readonly GlanceRig _rig = new();

    private static readonly TrackSummary Alpha = GlanceRig.Track("Alpha", bpm: 130);
    private static readonly TrackSummary Bravo = GlanceRig.Track("Bravo", bpm: 120);
    private static readonly TrackSummary Charlie = GlanceRig.Track("Charlie", bpm: 125);

    [Fact]
    public void Sends_every_result_in_the_shown_order_as_one_command()
    {
        _rig.Show(Charlie, Alpha, Bravo);
        _rig.Glance.Open();
        var raised = new List<int>();
        _rig.Glance.AddedAllToTrackList += raised.Add;

        _rig.Glance.AddAllToTrackList();

        var sent = Assert.Single(_rig.Log.OfType<LoadSongsToTrackList>());
        Assert.Equal(_rig.Glance.Rows.Select(r => r.FilePath), sent.Paths);
        Assert.Equal([3], raised);
    }

    [Fact]
    public void Follows_the_current_sort_order()
    {
        _rig.Show(Alpha, Bravo, Charlie);
        _rig.Glance.Open();
        _rig.Glance.SortBy(TrackListSortColumn.Bpm);

        _rig.Glance.AddAllToTrackList();

        var sent = Assert.Single(_rig.Log.OfType<LoadSongsToTrackList>());
        Assert.Equal([Bravo.FilePath, Charlie.FilePath, Alpha.FilePath], sent.Paths);
    }

    [Fact]
    public void Skips_songs_already_in_the_list()
    {
        _rig.Show(Alpha, Bravo, Charlie);
        _rig.PutInList(Bravo);
        _rig.Glance.Open();

        _rig.Glance.AddAllToTrackList();

        var sent = Assert.Single(_rig.Log.OfType<LoadSongsToTrackList>());
        Assert.DoesNotContain(Bravo.FilePath, sent.Paths);
        Assert.Equal(2, sent.Paths.Count);
    }

    [Fact]
    public void With_nothing_to_add_it_sends_nothing_and_raises_nothing()
    {
        _rig.Show(Alpha);
        _rig.PutInList(Alpha);
        _rig.Glance.Open();
        var raised = new List<int>();
        _rig.Glance.AddedAllToTrackList += raised.Add;

        _rig.Glance.AddAllToTrackList();

        Assert.Empty(_rig.Log.OfType<LoadSongsToTrackList>());
        Assert.Empty(raised);
        Assert.False(_rig.Glance.CanAddAllToTrackList);
    }

    [Fact]
    public void With_no_results_it_is_a_no_op()
    {
        _rig.Glance.Open();

        _rig.Glance.AddAllToTrackList();

        Assert.Empty(_rig.Log.OfType<LoadSongsToTrackList>());
    }
}
