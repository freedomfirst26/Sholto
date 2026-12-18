using Sholto.App.Library;
using Sholto.App.Storage;

namespace Sholto.App.Storage.Tests;

public class SqliteTrackCatalogGenreTests
{
    [Fact]
    public async Task Upsert_stores_genre_and_list_returns_it()
    {
        using var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);
        var file = Path.Combine(Path.GetDirectoryName(temp.Path)!, "a.mp3");
        await File.WriteAllBytesAsync(file, [1, 2, 3]);
        var catalog = new SqliteTrackCatalog(factory);

        await catalog.UpsertAsync([new Track(file, "T", "A", TimeSpan.FromMinutes(3), "Drum & Bass")]);

        var rows = await catalog.ListAsync();
        Assert.Equal("Drum & Bass", Assert.Single(rows).Track.Genre);
    }

    [Fact]
    public async Task Upsert_again_with_a_new_genre_overwrites_it()
    {
        using var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);
        var file = Path.Combine(Path.GetDirectoryName(temp.Path)!, "a.mp3");
        await File.WriteAllBytesAsync(file, [1, 2, 3]);
        var catalog = new SqliteTrackCatalog(factory);

        await catalog.UpsertAsync([new Track(file, "T", "A", TimeSpan.FromMinutes(3), "House")]);
        await catalog.UpsertAsync([new Track(file, "T", "A", TimeSpan.FromMinutes(3), "Techno")]);

        var rows = await catalog.ListAsync();
        Assert.Equal("Techno", Assert.Single(rows).Track.Genre);
    }
}
