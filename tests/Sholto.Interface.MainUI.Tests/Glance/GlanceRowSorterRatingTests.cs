using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Interface.MainUI.Tests.Glance;

public class GlanceRowSorterRatingTests
{
    private readonly GlanceRig _rig = new();

    private GlanceRow RowFor(string name, int rating)
    {
        var summary = GlanceRig.Track(name) with { Rating = rating };
        _rig.Show(summary);
        return new GlanceRow(_rig.Library.RowFor(summary.FilePath)!, new RankedTrack(summary, FitLevel.None, null, false), false);
    }

    [Fact]
    public void Rating_sorts_ascending_or_descending_with_unrated_results_last_either_way()
    {
        var rows = new[] { RowFor("A", 3), RowFor("B", 0), RowFor("C", 5), RowFor("D", 1) };
        var sorter = new GlanceRowSorter();

        var up = sorter.Sort(rows, TrackListSortColumn.Rating, ascending: true);
        var down = sorter.Sort(rows, TrackListSortColumn.Rating, ascending: false);

        Assert.Equal([1, 3, 5, 0], up.Select(r => r.Row.Rating).ToArray());
        Assert.Equal([5, 3, 1, 0], down.Select(r => r.Row.Rating).ToArray());
    }
}
