namespace Sholto.App.Setup.Downloads;

/// <summary>Downloads one file, with retries, and checks its SHA-256.</summary>
public interface IVerifiedDownloader
{
    /// <summary>Downloads <paramref name="url"/> to <paramref name="destination"/>. <paramref name="sha256"/> is the
    /// expected lowercase hex digest, or null for no check. Returns false (and leaves no file at
    /// <paramref name="destination"/>) when every attempt failed or the checksum did not match.</summary>
    Task<bool> DownloadAsync(Uri url, string? sha256, string destination, CancellationToken ct);
}
