using System.Security.Cryptography;

namespace Sholto.App.BeatTracking.Weights;

/// <summary>Fetches the converted weights over HTTPS on first run.</summary>
public sealed class BeatModelDownloader(HttpClient http) : IBeatModelDownloader
{
    private readonly HttpClient _http = http;

    public void Download(string url, string destination, string expectedSha256, CancellationToken ct)
    {
        var temp = destination + ".part";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            using (var response = _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).GetAwaiter().GetResult())
            {
                response.EnsureSuccessStatusCode();
                using var source = response.Content.ReadAsStream(ct);
                using var target = File.Create(temp);
                source.CopyTo(target);
            }
            if (!string.IsNullOrEmpty(expectedSha256))
            {
                using var check = File.OpenRead(temp);
                string actual = Convert.ToHexString(SHA256.HashData(check));
                if (!actual.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
                    throw new BeatModelUnavailableException($"The downloaded beat model is corrupt (SHA-256 {actual}, expected {expectedSha256}). Try again.");
            }
            File.Move(temp, destination, overwrite: true);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new BeatModelUnavailableException(
                $"Beat detection needs its model file, and it could not be downloaded from {url} ({ex.Message}). "
                + $"Connect to the internet and load the track again, or save the file to {destination} yourself.", ex);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
