using System.Security.Cryptography;
using Sholto.App.Setup.Output;

namespace Sholto.App.Setup.Downloads;

/// <summary>The real <see cref="IVerifiedDownloader"/>. Streams the response straight to the destination through a
/// SHA-256 hash, abandons an attempt that receives no bytes for <see cref="SetupOptions.DownloadStallTimeout"/>, and
/// retries a dropped connection or a stall up to <see cref="SetupOptions.DownloadAttempts"/> times in all. A client
/// error (4xx) is never retried, and a checksum mismatch is final. On any failure the destination file is deleted.</summary>
public sealed class VerifiedDownloader(HttpClient http, ISetupConsole console, SetupOptions options) : IVerifiedDownloader
{
    private const int BufferSize = 81920;
    private const double BytesPerMegabyte = 1024 * 1024;

    private readonly HttpClient _http = http;
    private readonly ISetupConsole _console = console;
    private readonly int _attempts = Math.Max(1, options.DownloadAttempts);
    private readonly TimeSpan _stallTimeout = options.DownloadStallTimeout;
    private readonly string _userAgent = options.UserAgent;

    public async Task<bool> DownloadAsync(Uri url, string? sha256, string destination, CancellationToken ct)
    {
        var name = FileName(url);
        var announced = false;
        var folder = Path.GetDirectoryName(Path.GetFullPath(destination));
        if (folder is not null) Directory.CreateDirectory(folder);

        for (var attempt = 1; attempt <= _attempts; attempt++)
        {
            var outcome = await TryOnceAsync(url, name, destination, announced, ct).ConfigureAwait(false);
            announced = outcome.Announced;

            if (outcome.Hash is not null)
            {
                if (sha256 is null || string.Equals(outcome.Hash, sha256, StringComparison.OrdinalIgnoreCase)) return true;

                Delete(destination);
                _console.Warn($"checksum mismatch for {name} (got {outcome.Hash}, expected {sha256.ToLowerInvariant()})");
                return false;
            }

            Delete(destination);
            if (!outcome.Retry) break;
            if (attempt < _attempts) _console.Info($"{name}: {outcome.Reason}, trying again ({attempt + 1}/{_attempts})");
            else _console.Warn($"could not download {name}: {outcome.Reason}");
        }

        return false;
    }

    private async Task<Attempt> TryOnceAsync(Uri url, string name, string destination, bool announced, CancellationToken ct)
    {
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
        stall.CancelAfter(_stallTimeout);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd(_userAgent);
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stall.Token)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var status = (int)response.StatusCode;
                var reason = $"HTTP {status} {response.ReasonPhrase}".TrimEnd();
                if (status is >= 400 and < 500)
                {
                    _console.Warn($"could not download {name}: {reason}");
                    return new Attempt(null, Retry: false, reason, announced);
                }
                return new Attempt(null, Retry: true, reason, announced);
            }

            if (!announced) Announce(name, response.Content.Headers.ContentLength);

            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var body = await response.Content.ReadAsStreamAsync(stall.Token).ConfigureAwait(false))
            await using (var file = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
            {
                var buffer = new byte[BufferSize];
                int read;
                while ((read = await body.ReadAsync(buffer, stall.Token).ConfigureAwait(false)) > 0)
                {
                    stall.CancelAfter(_stallTimeout); // bytes arrived: restart the stall clock
                    hash.AppendData(buffer, 0, read);
                    await file.WriteAsync(buffer.AsMemory(0, read), stall.Token).ConfigureAwait(false);
                }
            }

            return new Attempt(Convert.ToHexStringLower(hash.GetHashAndReset()), Retry: false, "", Announced: true);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new Attempt(null, Retry: true, $"no data for {_stallTimeout.TotalSeconds:0.#} s", Announced: true);
        }
        catch (HttpRequestException e)
        {
            return new Attempt(null, Retry: true, e.Message, announced);
        }
        catch (IOException e)
        {
            return new Attempt(null, Retry: true, e.Message, Announced: true);
        }
        catch (OperationCanceledException)
        {
            Delete(destination);
            throw;
        }
    }

    private void Announce(string name, long? length) =>
        _console.Info(length is { } bytes ? $"downloading {name} ({bytes / BytesPerMegabyte:0.0} MB)" : $"downloading {name}");

    private string FileName(Uri url) => Uri.UnescapeDataString(url.Segments.Length > 0 ? url.Segments[^1].TrimEnd('/') : url.Host);

    private void Delete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>How one attempt ended: <see cref="Hash"/> set when the whole body arrived.</summary>
    private sealed record Attempt(string? Hash, bool Retry, string Reason, bool Announced);
}
