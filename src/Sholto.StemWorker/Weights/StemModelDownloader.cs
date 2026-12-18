using System.Security.Cryptography;

namespace Sholto.StemWorker.Weights;

/// <summary>Fetches Meta's checkpoint over HTTPS on first use, onto the user's machine.</summary>
public sealed class StemModelDownloader(HttpClient http) : IStemModelDownloader
{
    private readonly HttpClient _http = http;

    public void Download(string url, string destination, long expectedBytes, string expectedSha256, CancellationToken ct)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            using (var response = _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).GetAwaiter().GetResult())
            {
                response.EnsureSuccessStatusCode();
                using var source = response.Content.ReadAsStream(ct);
                using var target = File.Create(destination);
                source.CopyTo(target);
            }
            var length = new FileInfo(destination).Length;
            if (expectedBytes > 0 && length != expectedBytes)
                throw new StemModelUnavailableException($"The downloaded stem model has {length} bytes, expected {expectedBytes}. Try again.");
            if (!string.IsNullOrEmpty(expectedSha256))
            {
                using var check = File.OpenRead(destination);
                var actual = Convert.ToHexString(SHA256.HashData(check));
                if (!actual.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
                    throw new StemModelUnavailableException($"The downloaded stem model is corrupt (SHA-256 {actual}, expected {expectedSha256}). Try again.");
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            if (File.Exists(destination)) File.Delete(destination);
            throw new StemModelUnavailableException(
                $"Stem separation needs Meta's htdemucs weights, and they could not be downloaded from {url} ({ex.Message}). "
                + "Connect to the internet and try again.", ex);
        }
        catch (StemModelUnavailableException)
        {
            if (File.Exists(destination)) File.Delete(destination);
            throw;
        }
    }
}
