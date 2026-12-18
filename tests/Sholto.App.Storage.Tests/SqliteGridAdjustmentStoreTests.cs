using Sholto.App.Library;
using Sholto.App.Storage;
using Microsoft.EntityFrameworkCore;

namespace Sholto.App.Storage.Tests;

public class SqliteGridAdjustmentStoreTests
{
    [Fact]
    public async Task Offset_saved_against_grid_v4_is_not_returned_for_v5_and_the_row_survives()
    {
        using var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);
        var file = Path.Combine(Path.GetDirectoryName(temp.Path)!, "a.mp3");
        await File.WriteAllBytesAsync(file, [1, 2, 3]);
        await new SqliteTrackCatalog(factory).UpsertAsync([new Track(file, "T", "A", TimeSpan.FromMinutes(3), "House")]);
        var store = new SqliteGridAdjustmentStore(factory);

        await store.PutAsync(file, null, -0.18, gridVersion: 4);

        Assert.Null(await store.TryGetAsync(file, gridVersion: 5));
        var same = await store.TryGetAsync(file, gridVersion: 4);
        Assert.Equal(-0.18, same!.Value.OffsetSec);
        await using var db = factory.CreateDbContext();
        Assert.Equal(1, await db.GridAdjustments.CountAsync());
    }

    [Fact]
    public async Task Saving_again_restamps_the_row_with_the_current_grid_version()
    {
        using var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);
        var file = Path.Combine(Path.GetDirectoryName(temp.Path)!, "a.mp3");
        await File.WriteAllBytesAsync(file, [1, 2, 3]);
        await new SqliteTrackCatalog(factory).UpsertAsync([new Track(file, "T", "A", TimeSpan.FromMinutes(3), "House")]);
        var store = new SqliteGridAdjustmentStore(factory);

        await store.PutAsync(file, null, -0.18, gridVersion: 4);
        await store.PutAsync(file, null, 0.05, gridVersion: 5);

        Assert.Equal(0.05, (await store.TryGetAsync(file, gridVersion: 5))!.Value.OffsetSec);
        Assert.Null(await store.TryGetAsync(file, gridVersion: 4));
    }
}
