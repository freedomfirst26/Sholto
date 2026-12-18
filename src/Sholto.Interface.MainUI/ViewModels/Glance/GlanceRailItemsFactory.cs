using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

public sealed class GlanceRailItemsFactory : IGlanceRailItemsFactory
{
    public IReadOnlyList<object> Create(IReadOnlyList<CrateRef> crates, IReadOnlyList<TagHit> tags,
        IReadOnlyList<GenreHit> genres, IReadOnlyList<GlanceChip> chips, IReadOnlyDictionary<int, int>? crateCounts,
        IReadOnlyDictionary<string, int>? tagCounts, IReadOnlyDictionary<string, int>? genreCounts, IReadOnlySet<string> trackListKeys, int trackListCount)
    {
        var items = new List<object>
        {
            new GlanceRailTrackList(trackListCount, chips.Any(c => c.Kind == GlanceChipKind.TrackList)),
            new GlanceRailHeader("CRATES", crates.Count),
        };
        items.AddRange(crates.Select(c => RailCrate(c, chips, crateCounts, trackListKeys)));
        items.Add(new GlanceRailHeader("TAGS", tags.Count));
        items.AddRange(tags.Select(t => RailTag(t, chips, tagCounts, trackListKeys)));
        if (genres.Count > 0)
        {
            items.Add(new GlanceRailHeader("GENRES", genres.Count));
            items.AddRange(genres.Select(g => RailGenre(g, chips, genreCounts, trackListKeys)));
        }
        return items;
    }

    private GlanceRailCrate RailCrate(CrateRef crate, IReadOnlyList<GlanceChip> chips,
        IReadOnlyDictionary<int, int>? crateCounts, IReadOnlySet<string> trackListKeys)
    {
        var active = chips.Any(c => c.Kind == GlanceChipKind.Crate && c.CrateId == crate.Id);
        var count = crateCounts is { } counts ? counts.GetValueOrDefault(crate.Id) : crate.TrackCount;
        return new GlanceRailCrate(crate, active, count, count == 0 && !active, trackListKeys.Contains($"crate:{crate.Id}"));
    }

    private GlanceRailGenre RailGenre(GenreHit genre, IReadOnlyList<GlanceChip> chips,
        IReadOnlyDictionary<string, int>? genreCounts, IReadOnlySet<string> trackListKeys)
    {
        var active = chips.Any(c => c.Kind == GlanceChipKind.Genre
                                    && string.Equals(c.Name, genre.Name, StringComparison.OrdinalIgnoreCase));
        var count = genreCounts is { } counts ? counts.GetValueOrDefault(genre.Name) : genre.TrackCount;
        return new GlanceRailGenre(genre, active, count, count == 0 && !active,
            trackListKeys.Contains("genre:" + genre.Name.ToLowerInvariant()));
    }

    private GlanceRailTag RailTag(TagHit tag, IReadOnlyList<GlanceChip> chips,
        IReadOnlyDictionary<string, int>? tagCounts, IReadOnlySet<string> trackListKeys)
    {
        var active = chips.Any(c => c.Kind == GlanceChipKind.Tag
                                    && string.Equals(c.Name, tag.Name, StringComparison.OrdinalIgnoreCase));
        var count = tagCounts is { } counts ? counts.GetValueOrDefault(tag.Name) : tag.TrackCount;
        return new GlanceRailTag(tag, active, count, count == 0 && !active,
            trackListKeys.Contains("tag:" + tag.Name.ToLowerInvariant()));
    }
}
