using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>Makes the items the Glance rail lists.</summary>
public interface IGlanceRailItemsFactory
{
    /// <summary>The pinned Track List entry, then the "CRATES" header with its count and the crate items, then the "TAGS" header and the tag items, then the "GENRES" header and the genre items (no header when there are no genres).
    /// A crate, tag or genre is active when a chip filters on it; its count is the scope count when one is known, else its own.</summary>
    IReadOnlyList<object> Create(IReadOnlyList<CrateRef> crates, IReadOnlyList<TagHit> tags,
        IReadOnlyList<GenreHit> genres, IReadOnlyList<GlanceChip> chips, IReadOnlyDictionary<int, int>? crateCounts,
        IReadOnlyDictionary<string, int>? tagCounts, IReadOnlyDictionary<string, int>? genreCounts, IReadOnlySet<string> trackListKeys, int trackListCount);
}
