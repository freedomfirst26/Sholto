using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>Sorts the Glance table by Artist, Track, Genre, BPM, Key or Time; the order of ties is the relevance order.</summary>
public sealed class GlanceRowSorter : IGlanceRowSorter
{
    public IReadOnlyList<GlanceRow> Sort(IReadOnlyList<GlanceRow> rows, TrackListSortColumn column, bool ascending)
    {
        if (column == TrackListSortColumn.None || rows.Count < 2) return rows;
        var keyed = rows.Where(r => KeyOf(r, column) is not null);
        var sorted = ascending ? keyed.OrderBy(r => KeyOf(r, column)) : keyed.OrderByDescending(r => KeyOf(r, column));
        return sorted.Concat(rows.Where(r => KeyOf(r, column) is null)).ToList();
    }

    private IComparable? KeyOf(GlanceRow r, TrackListSortColumn column) => column switch
    {
        TrackListSortColumn.Artist => r.Row.Artist.Length == 0 ? null : r.Row.Artist.ToLowerInvariant(),
        TrackListSortColumn.Title => r.Row.Title.Length == 0 ? null : r.Row.Title.ToLowerInvariant(),
        TrackListSortColumn.Genre => r.Row.Genre.Length == 0 ? null : r.Row.Genre.ToLowerInvariant(),
        TrackListSortColumn.Bpm => r.Row.Bpm is { } bpm ? bpm * r.Row.BpmMultiplier : null,
        TrackListSortColumn.Key => r.Row.MusicalKey is { } key ? key.CamelotNumber * 2 + (key.IsMajor ? 1 : 0) : null,
        TrackListSortColumn.Time => r.Row.Duration,
        TrackListSortColumn.Rating => r.Row.Rating > 0 ? r.Row.Rating : null,
        _ => null,
    };
}
