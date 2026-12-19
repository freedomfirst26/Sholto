namespace Sholto.App.Setup.Releases;

/// <summary>The release archive to install.</summary>
/// <param name="Tag">The release's tag, written to the version file once the install succeeds.</param>
/// <param name="Url">Where the archive for this OS downloads from.</param>
public sealed record ReleaseAsset(string Tag, Uri Url);
