namespace Sholto.StemWorker.Weights;

public interface IStemModelDownloader
{
    /// <summary>Downloads <paramref name="url"/> to <paramref name="destination"/>, checking its size and SHA-256.</summary>
    void Download(string url, string destination, long expectedBytes, string expectedSha256, CancellationToken ct);
}
