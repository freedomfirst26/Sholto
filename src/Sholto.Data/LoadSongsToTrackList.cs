namespace Sholto.Data;

/// <summary>Append many songs to the Track List in the order given, as one change. Songs already in the list are left where they are. The App handles it.</summary>
/// <param name="Paths">File paths, in the order they should land.</param>
/// <param name="Origin">Who sent it.</param>
public readonly record struct LoadSongsToTrackList(IReadOnlyList<string> Paths, Origin Origin) : ICommand;
