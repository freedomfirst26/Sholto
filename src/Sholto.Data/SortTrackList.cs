namespace Sholto.Data;

/// <summary>Order the Track List by a column: a new column sorts ascending, the same column again flips the
/// direction. A later drag returns the list to manual order.</summary>
/// <param name="Column">The column to sort by.</param>
/// <param name="Origin">Who sent it.</param>
public readonly record struct SortTrackList(TrackListSortColumn Column, Origin Origin) : ICommand;
