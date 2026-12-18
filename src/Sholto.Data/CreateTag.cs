namespace Sholto.Data;

/// <summary>Create a tag named <see cref="Name"/> with no tracks; when <see cref="TrackId"/> is not <see cref="Guid.Empty"/>
/// that track is tagged with it. Reported by <see cref="TagCreated"/> (and <see cref="TagAddAttempted"/> for the track).</summary>
public readonly record struct CreateTag(string Name, Guid TrackId, Origin Origin) : ICommand;
