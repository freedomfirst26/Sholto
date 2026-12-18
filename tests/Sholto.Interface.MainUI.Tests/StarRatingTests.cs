using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>Setting and clearing a star rating from the Track List, and the click rule both lists share.</summary>
public class StarRatingTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly TrackListViewModel _vm;
    private readonly F9RecordingCommandHandler<SetTrackRating> _ratings = new();

    public StarRatingTests()
    {
        _vm = new TrackListViewModel(_bus, _bus);
        _bus.Register<SetTrackRating>(_ratings);
    }

    [Theory]
    [InlineData(0, 3, 3)]
    [InlineData(2, 5, 5)]
    [InlineData(4, 1, 1)]
    [InlineData(3, 3, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(2, 0, 2)]
    [InlineData(2, 6, 2)]
    public void A_click_sets_that_star_and_the_current_one_again_clears(int current, int clicked, int expected) =>
        Assert.Equal(expected, current.AfterClick(clicked));

    [Fact]
    public void Clicking_a_star_sends_the_new_rating_and_clicking_the_current_star_sends_zero()
    {
        _vm.ClickStar("/m/a.mp3", 0, 4);
        _vm.ClickStar("/m/a.mp3", 4, 4);

        Assert.Equal([4, 0], _ratings.Received.Select(r => r.Rating).ToArray());
        Assert.All(_ratings.Received, r => Assert.Equal("/m/a.mp3", r.FilePath));
    }

    [Fact]
    public void Rating_a_song_by_key_sends_that_exact_rating_clamped_and_nothing_without_a_song()
    {
        _vm.RateSong("/m/a.mp3", 5);
        _vm.RateSong("/m/a.mp3", 0);
        _vm.RateSong("/m/a.mp3", 9);
        _vm.RateSong(null, 3);

        Assert.Equal([5, 0, 5], _ratings.Received.Select(r => r.Rating).ToArray());
    }

    [Fact]
    public void The_rating_header_shows_its_sort_arrow_once_the_App_announces_the_sort()
    {
        Assert.Equal("", _vm.RatingSortMark);

        _bus.Publish(new TrackListChanged([], 0) { SortColumn = TrackListSortColumn.Rating, SortAscending = false });

        Assert.Equal("▼", _vm.RatingSortMark);
        Assert.Equal("", _vm.ArtistSortMark);
    }
}
