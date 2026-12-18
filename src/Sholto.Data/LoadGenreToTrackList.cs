namespace Sholto.Data;

/// <summary>Append a snapshot of the songs of one genre (ignoring case) to the Track List, de-duplicated, as one source.</summary>
/// <param name="Origin">Who sent it.</param>
public readonly record struct LoadGenreToTrackList(string Genre, Origin Origin) : ICommand;
