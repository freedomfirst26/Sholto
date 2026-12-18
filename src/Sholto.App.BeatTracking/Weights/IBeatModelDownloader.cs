namespace Sholto.App.BeatTracking.Weights;

public interface IBeatModelDownloader
{
    /// <summary>Downloads <paramref name="url"/> to <paramref name="destination"/> (through a temporary file),
    /// checking the SHA-256 when given. Throws <see cref="BeatModelUnavailableException"/> with a plain message when offline or corrupt.</summary>
    void Download(string url, string destination, string expectedSha256, CancellationToken ct);
}
