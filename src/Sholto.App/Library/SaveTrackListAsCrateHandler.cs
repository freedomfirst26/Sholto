using Sholto.App.Glance;
using Sholto.Data;

namespace Sholto.App.Library;

/// <summary>Executes <see cref="SaveTrackListAsCrate"/>: copies the Track List's songs, in order, into a new crate
/// and leaves the list as it is. A name that is already a crate gets " 2", " 3"... added, so the copy never lands in
/// an older crate. The database work is async; the outcome is published on the app thread as
/// <see cref="TrackListSavedAsCrate"/>. Songs the catalog does not know are skipped.</summary>
public sealed class SaveTrackListAsCrateHandler(ILibrarySession library, ITrackList trackList, IAppThread appThread,
    IEventPublisher publisher, ICrateMembershipCache membership, ILog log) : ICommandHandler<SaveTrackListAsCrate>
{
    private readonly ILibrarySession _library = library;
    private readonly ITrackList _trackList = trackList;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly ICrateMembershipCache _membership = membership;
    private readonly ILog _log = log;

    public void Handle(in SaveTrackListAsCrate command)
    {
        var name = command.Name.Trim();
        if (name.Length == 0) return;
        // Read on the app thread, where the list and the catalog live.
        var ids = _trackList.Entries
            .Select(e => _library.TrackIdFor(e.Path))
            .Where(id => id != Guid.Empty)
            .ToList();
        if (ids.Count == 0) return;
        _ = SaveAsync(name, ids);
    }

    private async Task SaveAsync(string name, IReadOnlyList<Guid> ids)
    {
        var crates = _library.Crates;
        if (crates is null) return;
        try
        {
            var taken = (await crates.SearchAsync(name)).Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var unique = name;
            for (var n = 2; taken.Contains(unique); n++) unique = $"{name} {n}";
            var crateId = await crates.CreateAsync(unique);
            foreach (var id in ids) await crates.AddTrackAsync(crateId, id);
            _log.Info($"saved the Track List as \"{unique}\" ({ids.Count} songs)");
            _appThread.Post(() =>
            {
                _membership.Invalidate();
                _publisher.Publish(new TrackListSavedAsCrate(unique, ids.Count));
            });
        }
        catch (Exception ex) { _log.Error($"save as crate failed: {ex.Message}"); }
    }
}
