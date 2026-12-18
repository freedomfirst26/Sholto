namespace Sholto.Data;

/// <summary>Copy the Track List's songs, in order, into a new crate called <paramref name="Name"/>; the Track List
/// itself is unchanged. A name already taken gets a number added. Reported by <see cref="TrackListSavedAsCrate"/>.</summary>
public readonly record struct SaveTrackListAsCrate(string Name, Origin Origin) : ICommand;
