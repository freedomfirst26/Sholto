namespace Sholto.App.Library.Catalog;

/// <summary>Persistent catalog of the tracks the scanner has seen.</summary>
public interface ITrackCatalog
{
    /// <summary>Insert tracks whose path is unknown and refresh title, artist, genre, duration,
    /// file size and mtime of those already known. Tracks whose file no longer exists on
    /// disk are skipped (neither inserted nor updated). Nothing is ever deleted. The
    /// result maps every catalog path to its id and lists the newly inserted ids. A rating the file carries is
    /// taken only when the stored rating is 0.</summary>
    Task<TrackUpsertResult> UpsertAsync(IReadOnlyList<Track> tracks);

    /// <summary>Every track the catalog holds, as last scanned, without touching the disk. Includes files that
    /// have since gone: the caller checks the disk if it matters.</summary>
    Task<IReadOnlyList<CatalogTrack>> ListAsync();

    /// <summary>Store a star rating (0 to 5) for one track. A scan only fills in a rating while the stored one is 0.</summary>
    Task SetRatingAsync(Guid trackId, int rating);
}
