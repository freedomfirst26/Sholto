using Sholto.App.Glance;
using Sholto.App.Library.Crates;
using Sholto.App.Library.Tags;
using Sholto.Data;

namespace Sholto.App.Library;

/// <summary>Executes the library commands an interface sends: highlight a row, tag a track, remove a tag, add a track to a crate. Thin: each calls the library
/// session or its database services. The database calls are async; their outcomes are published on the
/// app thread as facts (<see cref="TagAddAttempted"/>, <see cref="TrackAddedToCrate"/>).</summary>
public sealed class LibraryCommandHandlers(ILibrarySession library, IAppThread appThread, IEventPublisher publisher, ICrateMembershipCache membership,
    ILog tagsLog, ILog crateLog) :
    ICommandHandler<SelectTrack>,
    ICommandHandler<SetTrackRating>,
    ICommandHandler<AddTagToTrack>,
    ICommandHandler<RemoveTagFromTrack>,
    ICommandHandler<AddTrackToCrate>,
    ICommandHandler<CreateCrate>,
    ICommandHandler<CreateTag>
{
    private readonly ILibrarySession _library = library;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly ICrateMembershipCache _membership = membership;
    private readonly ILog _tagsLog = tagsLog;
    private readonly ILog _crateLog = crateLog;

    public void Handle(in SelectTrack command)
    {
        if (command.Clamp) _library.Select(command.Index);
        else _library.SetSelectedIndex(command.Index);
    }

    public void Handle(in SetTrackRating command) => _library.SetRating(command.FilePath, command.Rating);

    public void Handle(in AddTagToTrack command) => _ = AddTagAsync(command.TrackId, command.Name);

    public void Handle(in RemoveTagFromTrack command) => _ = RemoveTagAsync(command.TrackId, command.Name);

    public void Handle(in AddTrackToCrate command) =>
        _ = AddToCrateAsync(command.TrackId, command.CrateId, command.CrateName, command.Create);

    public void Handle(in CreateCrate command) => _ = CreateCrateAsync(command.Name, command.TrackId);

    public void Handle(in CreateTag command) => _ = CreateTagAsync(command.Name, command.TrackId);

    private async Task CreateCrateAsync(string name, Guid trackId)
    {
        var crates = _library.Crates;
        if (crates is null) return;
        try
        {
            name = name.Trim();
            var existed = (await crates.SearchAsync(name)).Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
            var id = await crates.CreateAsync(name);
            if (trackId != Guid.Empty) await crates.AddTrackAsync(id, trackId);
            _crateLog.Info($"created crate \"{name}\"");
            _appThread.Post(() =>
            {
                _membership.Invalidate();
                if (!existed) _publisher.Publish(new CrateCreated(name));
                if (trackId != Guid.Empty) _publisher.Publish(new TrackAddedToCrate(name, trackId));
            });
        }
        catch (Exception ex) { _crateLog.Error($"create failed: {ex.Message}"); }
    }

    private async Task CreateTagAsync(string name, Guid trackId)
    {
        var tags = _library.Tags;
        if (tags is null) return;
        try
        {
            var created = await tags.CreateTagAsync(name, default);
            if (created.StoredName is not { } stored) return;
            // The track is tagged before the fact goes out, so the rail's count for the new tag is already right.
            if (trackId != Guid.Empty) await AddTagAsync(trackId, stored);
            if (created.Outcome == AddTagOutcome.Added) _appThread.Post(() => _publisher.Publish(new TagCreated(stored)));
        }
        catch (Exception ex) { _tagsLog.Error($"create failed: {ex.Message}"); }
    }

    private async Task AddTagAsync(Guid trackId, string name)
    {
        var tags = _library.Tags;
        if (tags is null)
        {
            Announce(new TagAddAttempted(trackId, TagAddOutcome.Unavailable, null, 0));
            return;
        }
        try
        {
            var result = await tags.AddTagAsync(trackId, name, default);
            var limit = result.Outcome switch
            {
                AddTagOutcome.RejectedTooLong => TagNameNormalizer.MaxLength,
                AddTagOutcome.RejectedLimitReached => ITagService.MaxTagsPerTrack,
                _ => 0,
            };
            Announce(new TagAddAttempted(trackId, Map(result.Outcome), result.StoredName, limit));
        }
        catch (Exception ex) { _tagsLog.Error($"add failed: {ex.Message}"); }
    }

    private async Task RemoveTagAsync(Guid trackId, string name)
    {
        var tags = _library.Tags;
        if (tags is null) return;
        try { await tags.RemoveTagAsync(trackId, name, default); }
        catch (Exception ex) { _tagsLog.Error($"remove failed: {ex.Message}"); }
    }

    private async Task AddToCrateAsync(Guid trackId, int crateId, string crateName, bool create)
    {
        var crates = _library.Crates;
        if (crates is null) return;
        try
        {
            var id = create ? await crates.CreateAsync(crateName) : crateId;
            await crates.AddTrackAsync(id, trackId);
            _crateLog.Info($"added track {trackId} to \"{crateName}\"");
            _appThread.Post(() =>
            {
                _membership.Invalidate();
                _publisher.Publish(new TrackAddedToCrate(crateName, trackId));
            });
        }
        catch (Exception ex) { _crateLog.Error($"add failed: {ex.Message}"); }
    }

    private void Announce(TagAddAttempted attempt) => _appThread.Post(() => _publisher.Publish(attempt));

    private TagAddOutcome Map(AddTagOutcome outcome) => outcome switch
    {
        AddTagOutcome.Added => TagAddOutcome.Added,
        AddTagOutcome.AlreadyPresent => TagAddOutcome.AlreadyPresent,
        AddTagOutcome.RejectedEmpty => TagAddOutcome.RejectedEmpty,
        AddTagOutcome.RejectedTooLong => TagAddOutcome.RejectedTooLong,
        AddTagOutcome.RejectedLimitReached => TagAddOutcome.RejectedLimitReached,
        _ => TagAddOutcome.RejectedTrackNotFound,
    };
}
