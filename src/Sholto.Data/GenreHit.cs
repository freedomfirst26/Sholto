namespace Sholto.Data;

/// <summary>A genre read from the song files and how many library tracks carry it, as a query answers it.</summary>
public sealed record GenreHit(string Name, int TrackCount);
