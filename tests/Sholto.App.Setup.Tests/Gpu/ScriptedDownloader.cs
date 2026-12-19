using System.IO.Compression;
using Sholto.App.Setup.Downloads;

namespace Sholto.App.Setup.Tests.Gpu;

/// <summary>An <see cref="IVerifiedDownloader"/> that touches no network: each URL is answered with a zip built in the
/// test from (entry path, content) pairs, or fails as a checksum mismatch would (false, no file). Records every
/// destination, in order.</summary>
public sealed class ScriptedDownloader : IVerifiedDownloader
{
    private readonly Dictionary<Uri, (string Path, string Content)[]> _zips = [];
    private readonly HashSet<Uri> _failing = [];
    private readonly List<string> _destinations = [];

    /// <summary>Every destination asked for, in order.</summary>
    public IReadOnlyList<string> Destinations => _destinations;

    /// <summary>Answers <paramref name="url"/> with a zip holding <paramref name="entries"/>.</summary>
    public void Serve(Uri url, params (string Path, string Content)[] entries) => _zips[url] = entries;

    /// <summary>Makes <paramref name="url"/> fail, as a checksum mismatch does.</summary>
    public void Fail(Uri url) => _failing.Add(url);

    public Task<bool> DownloadAsync(Uri url, string? sha256, string destination, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _destinations.Add(destination);
        if (_failing.Contains(url) || !_zips.TryGetValue(url, out var entries)) return Task.FromResult(false);

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        using (var zip = ZipFile.Open(destination, ZipArchiveMode.Create))
            foreach (var (path, content) in entries)
            {
                using var writer = new StreamWriter(zip.CreateEntry(path).Open());
                writer.Write(content);
            }
        return Task.FromResult(true);
    }
}
