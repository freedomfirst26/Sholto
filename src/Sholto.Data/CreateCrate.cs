namespace Sholto.Data;

/// <summary>Create an empty crate named <see cref="Name"/>; when <see cref="TrackId"/> is not <see cref="Guid.Empty"/>
/// that track is filed in it. Reported by <see cref="CrateCreated"/> (and <see cref="TrackAddedToCrate"/> for the track).</summary>
public readonly record struct CreateCrate(string Name, Guid TrackId, Origin Origin) : ICommand;
