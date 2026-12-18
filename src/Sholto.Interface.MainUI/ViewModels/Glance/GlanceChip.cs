using Sholto.Interface.MainUI.Controls.Chips;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>A crate, a tag, a genre or the Track List the person added to the search box. A rail click leaves one chip; chips added another way can stack and the list must match all of them.</summary>
/// <param name="Kind">Crate, tag, genre or Track List.</param>
/// <param name="CrateId">The crate's id; 0 for a tag or the Track List.</param>
/// <param name="Name">The crate's, tag's or genre's name, as the rail showed it.</param>
public sealed record GlanceChip(GlanceChipKind Kind, int CrateId, string Name)
{
    /// <summary>The look the shared chip control gives this chip.</summary>
    public SourceChipKind ChipKind => Kind switch
    {
        GlanceChipKind.Crate => SourceChipKind.Crate,
        GlanceChipKind.TrackList => SourceChipKind.Songs,
        GlanceChipKind.Genre => SourceChipKind.Genre,
        _ => SourceChipKind.Tag,
    };
}
