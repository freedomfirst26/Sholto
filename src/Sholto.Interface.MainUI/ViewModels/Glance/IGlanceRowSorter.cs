using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>Orders the Glance table's rows by one column, as the Track List's sort does.</summary>
public interface IGlanceRowSorter
{
    /// <summary>The rows by <paramref name="column"/>, ascending or descending; rows with no value go last either way.
    /// <see cref="TrackListSortColumn.None"/> returns them as given (the relevance order).</summary>
    IReadOnlyList<GlanceRow> Sort(IReadOnlyList<GlanceRow> rows, TrackListSortColumn column, bool ascending);
}
