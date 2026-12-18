using Sholto.App.Library;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>Genres come from the catalogue rows: the SearchGenres query lists and orders them, and
/// LoadGenreToTrackList appends exactly the rows of one genre under the source key genre:&lt;lower&gt;.</summary>
public class GenreLibraryTests
{
    private static readonly Origin From = new(InterfaceIds.Bench, "test", "genre");

    private static Track T(string name, string genre) =>
        new($"/music/{name}.mp3", name, "Artist", TimeSpan.FromMinutes(3), genre);

    private static readonly Track[] Library =
    [
        T("a", "Tech House"), T("b", "Tech House"), T("c", "Tech House"),
        T("d", "House"), T("e", "house"),
        T("f", "Deep House"), T("g", "Deep House"),
        T("h", "Disco"),
        T("i", ""),
    ];

    private static async Task<LibrarySessionRig> ScannedAsync()
    {
        var rig = new LibrarySessionRig(Library);
        await rig.Library.ScanAsync("/music", rig.Stack());
        return rig;
    }

    [Fact]
    public async Task SearchGenres_with_no_text_orders_by_count_then_name_and_skips_empty_genres()
    {
        var rig = await ScannedAsync();
        var handlers = new LibraryQueryHandlers(rig.Library);

        var hits = await handlers.Handle(new SearchGenres("", 10));

        Assert.Equal(
            [("Tech House", 3), ("Deep House", 2), ("House", 2), ("Disco", 1)],
            hits.Select(h => (h.Name, h.TrackCount)).ToArray());
    }

    [Fact]
    public async Task SearchGenres_puts_prefix_matches_before_substring_matches_and_honours_the_limit()
    {
        var rig = await ScannedAsync();
        var handlers = new LibraryQueryHandlers(rig.Library);

        var hits = await handlers.Handle(new SearchGenres("house", 10));
        Assert.Equal(["House", "Tech House", "Deep House"], hits.Select(h => h.Name).ToArray());

        var limited = await handlers.Handle(new SearchGenres("house", 1));
        Assert.Equal(["House"], limited.Select(h => h.Name).ToArray());
    }

    [Fact]
    public async Task LoadGenreToTrackList_adds_exactly_the_rows_of_that_genre_under_a_lowercase_source_key()
    {
        var rig = await ScannedAsync();
        var list = new TrackList(rig.Library, new ImmediateAppThread(), rig.Bus, new RecordingLogFactory().Create("TrackList"));

        list.Handle(new LoadGenreToTrackList("Tech House", From));

        var source = Assert.Single(list.Sources);
        Assert.Equal(("genre:tech house", TrackListSourceKind.Genre, 3), (source.Key, source.Kind, source.Count));
        Assert.Equal(
            ["/music/a.mp3", "/music/b.mp3", "/music/c.mp3"],
            list.Entries.Select(e => e.Path).Order().ToArray());
    }
}
