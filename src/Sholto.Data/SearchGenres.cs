namespace Sholto.Data;

/// <summary>Genres in the library matching a search text (names starting with it first, then containing it);
/// an empty text lists the most-used genres. Counted over the catalogue rows, so it works with no database.</summary>
public readonly record struct SearchGenres(string Query, int Limit) : IQuery<Task<IReadOnlyList<GenreHit>>>;
