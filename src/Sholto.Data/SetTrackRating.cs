namespace Sholto.Data;

/// <summary>Give a song a star rating: 1 to 5 stars, 0 to clear it. Kept in the library database, never written to the file.</summary>
/// <param name="FilePath">The song's file path, as in the library.</param>
/// <param name="Rating">0 (unrated) to 5; other values are clamped.</param>
/// <param name="Origin">Who sent it.</param>
public readonly record struct SetTrackRating(string FilePath, int Rating, Origin Origin) : ICommand;
