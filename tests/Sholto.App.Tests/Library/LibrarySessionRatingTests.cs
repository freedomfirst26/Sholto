using Sholto.App.Library;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>Star ratings in the library session and the Track List's Rating sort.</summary>
public class LibrarySessionRatingTests
{
    private static readonly Origin From = new(InterfaceIds.Bench, "test", "rating");
    private static readonly string A = LibrarySessionRig.Alpha.FilePath;
    private static readonly string B = LibrarySessionRig.Bravo.FilePath;
    private static readonly string C = LibrarySessionRig.Charlie.FilePath;

    private readonly LibrarySessionRig _rig = new();

    private async Task<ITrackList> ReadyAsync()
    {
        await _rig.Library.ScanAsync("/music", null);
        return new TrackList(_rig.Library, new ImmediateAppThread(), _rig.Bus, new RecordingLogFactory().Create("TrackList"));
    }

    [Fact]
    public async Task Setting_a_rating_updates_the_row_and_announces_it_and_zero_clears_it()
    {
        await ReadyAsync();
        var changes = new RecordingHandler<TrackSummaryChanged>();
        _rig.Bus.Subscribe(changes);

        _rig.Library.SetRating(A, 4);
        Assert.Equal(4, _rig.Library.SummaryFor(A)!.Rating);
        Assert.Equal(4, changes.Received[^1].Summary.Rating);

        _rig.Library.SetRating(A, 0);
        Assert.Equal(0, _rig.Library.SummaryFor(A)!.Rating);
    }

    [Fact]
    public async Task A_rating_outside_zero_to_five_is_clamped_and_an_unknown_file_is_ignored()
    {
        await ReadyAsync();

        _rig.Library.SetRating(A, 12);
        _rig.Library.SetRating("/nowhere.mp3", 3);

        Assert.Equal(5, _rig.Library.SummaryFor(A)!.Rating);
        Assert.Null(_rig.Library.SummaryFor("/nowhere.mp3"));
    }

    [Fact]
    public async Task Sorting_by_rating_puts_the_best_first_when_flipped_and_unrated_songs_last_either_way()
    {
        var list = await ReadyAsync();
        list.Handle(new LoadSongsToTrackList([A, B, C], From));
        _rig.Library.SetRating(A, 2);
        _rig.Library.SetRating(C, 5);

        list.Handle(new SortTrackList(TrackListSortColumn.Rating, From));
        Assert.Equal([A, C, B], list.Entries.Select(e => e.Path).ToArray());

        list.Handle(new SortTrackList(TrackListSortColumn.Rating, From));
        Assert.Equal([C, A, B], list.Entries.Select(e => e.Path).ToArray());
    }
}
