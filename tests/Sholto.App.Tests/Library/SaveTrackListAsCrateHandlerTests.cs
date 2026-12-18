using Sholto.App.Glance;
using Sholto.App.Library;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>Save as crate: the Track List's songs, in order, land in a new crate; the list itself is unchanged; a taken
/// name gets a number. The fakes answer with completed tasks and the app thread is immediate, so each save is done
/// when Handle returns.</summary>
public class SaveTrackListAsCrateHandlerTests
{
    private static readonly Origin From = new(InterfaceIds.Bench, "test", "save-as-crate");
    private static readonly string A = LibrarySessionRig.Alpha.FilePath;
    private static readonly string B = LibrarySessionRig.Bravo.FilePath;
    private static readonly string C = LibrarySessionRig.Charlie.FilePath;

    private readonly LibrarySessionRig _rig = new();
    private readonly RecordingHandler<TrackListSavedAsCrate> _saved = new();
    private ITrackList _list = null!;
    private SaveTrackListAsCrateHandler _handler = null!;
    private Guid _alpha;
    private Guid _charlie;

    private async Task ReadyAsync()
    {
        _alpha = _rig.Catalog.Assign(A);
        _rig.Catalog.Assign(B);
        _charlie = _rig.Catalog.Assign(C);
        var tags = new F9TagService();
        await _rig.Library.ScanAsync("/music", _rig.Stack());
        _rig.Library.AttachServices(tags, _rig.Crates);
        _rig.Bus.Subscribe(_saved);
        _list = new TrackList(_rig.Library, new ImmediateAppThread(), _rig.Bus, new RecordingLogFactory().Create("TrackList"));
        _handler = new SaveTrackListAsCrateHandler(_rig.Library, _list, new ImmediateAppThread(), _rig.Bus,
            new CrateMembershipCache(_rig.Library), new RecordingLogFactory().Create("Crate"));
    }

    private async Task<IReadOnlyList<Guid>> MembersAsync(string name)
    {
        var crate = (await _rig.Crates.SearchAsync(name)).Single(c => c.Name == name);
        return await _rig.Crates.TrackIdsAsync(crate.Id);
    }

    [Fact]
    public async Task The_songs_land_in_a_new_crate_in_list_order_and_the_list_is_unchanged()
    {
        await ReadyAsync();
        _list.Handle(new LoadSongToTrackList(C, From));
        _list.Handle(new LoadSongToTrackList(A, From));

        _handler.Handle(new SaveTrackListAsCrate("Session 2026-12-16", From));

        Assert.Equal([_charlie, _alpha], await MembersAsync("Session 2026-12-16"));
        Assert.Equal([C, A], _list.Entries.Select(e => e.Path));
        Assert.Equal([new TrackListSavedAsCrate("Session 2026-12-16", 2)], _saved.Received);
    }

    [Fact]
    public async Task A_name_that_is_already_a_crate_gets_a_number_instead_of_filling_the_old_crate()
    {
        await ReadyAsync();
        _list.Handle(new LoadSongToTrackList(A, From));
        _handler.Handle(new SaveTrackListAsCrate("Night", From));
        _list.Handle(new LoadSongToTrackList(C, From));

        _handler.Handle(new SaveTrackListAsCrate("Night", From));

        Assert.Equal([_alpha], await MembersAsync("Night"));
        Assert.Equal([_alpha, _charlie], await MembersAsync("Night 2"));
        Assert.Equal("Night 2", _saved.Received[^1].CrateName);
    }

    [Fact]
    public async Task An_empty_list_or_a_blank_name_saves_nothing()
    {
        await ReadyAsync();
        _handler.Handle(new SaveTrackListAsCrate("Night", From));
        _list.Handle(new LoadSongToTrackList(A, From));
        _handler.Handle(new SaveTrackListAsCrate("   ", From));

        Assert.Empty(_saved.Received);
        Assert.Empty(await _rig.Crates.SearchAsync(""));
    }
}
