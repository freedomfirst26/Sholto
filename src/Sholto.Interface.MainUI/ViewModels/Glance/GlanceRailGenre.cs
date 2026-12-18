using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>A genre (read from the song files) in the rail, with its place in the chip filter.</summary>
/// <param name="Genre">The genre.</param>
/// <param name="IsActive">A chip for this genre is in the search box.</param>
/// <param name="Count">Tracks you would get by adding it: the chip scope's overlap with the genre while any chip
/// is active, otherwise the genre's own size. Follows the applied result, not the request.</param>
/// <param name="IsZero">Adding it would leave nothing. Never set on an active item.</param>
/// <param name="IsInTrackList">Its source is already in the Track List.</param>
public sealed record GlanceRailGenre(GenreHit Genre, bool IsActive, int Count, bool IsZero, bool IsInTrackList = false)
{
    public string Name => Genre.Name;
}
