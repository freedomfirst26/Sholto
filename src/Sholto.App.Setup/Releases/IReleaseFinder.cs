namespace Sholto.App.Setup.Releases;

/// <summary>Finds the release archive to install.</summary>
public interface IReleaseFinder
{
    /// <summary>The archive of release <paramref name="tag"/>, or of the latest release when it is null. Returns null,
    /// having said why, when there is no such release, it has no archive for this OS, or GitHub cannot be reached.</summary>
    Task<ReleaseAsset?> FindAsync(string? tag, CancellationToken ct);
}
