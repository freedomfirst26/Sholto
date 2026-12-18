using ATL;

namespace Sholto.App.Library;

public sealed class TrackScanner(IFileRatingScale ratingScale) : ITrackScanner
{
    private readonly IFileRatingScale _ratingScale = ratingScale;

    private readonly HashSet<string> SupportedExtensions =
        [".wav", ".mp3", ".flac", ".aiff", ".aif", ".m4a"];

    public Task<IReadOnlyList<Track>> ScanAsync(
        string directory,
        CancellationToken cancellationToken = default) =>
        Task.Run(() => Scan(directory, cancellationToken), cancellationToken);

    private IReadOnlyList<Track> Scan(string directory, CancellationToken ct)
    {
        if (!Directory.Exists(directory))
            return [];

        return Directory
            .EnumerateFiles(directory, "*.*", SearchOption.AllDirectories)
            .TakeWhile(_ => !ct.IsCancellationRequested)
            .Where(f => SupportedExtensions.Contains(
                Path.GetExtension(f).ToLowerInvariant()))
            .Select(ReadTrack)
            .OfType<Track>()
            .ToList();
    }

    /// <summary>Trim and collapse whitespace; empty when the tag is missing or blank.</summary>
    private string Clean(string? raw) =>
        string.IsNullOrWhiteSpace(raw)
            ? ""
            : string.Join(' ', raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private Track? ReadTrack(string path)
    {
        try
        {
            var meta = new ATL.Track(path);
            return new Track(
                FilePath: Path.GetFullPath(path),
                Title: string.IsNullOrWhiteSpace(meta.Title)
                    ? Path.GetFileNameWithoutExtension(path)
                    : meta.Title,
                Artist: string.IsNullOrWhiteSpace(meta.Artist)
                    ? "Unknown"
                    : meta.Artist,
                Duration: TimeSpan.FromMilliseconds(meta.DurationMs),
                Genre: Clean(meta.Genre),
                Rating: _ratingScale.StarsFromPopularity(meta.Popularity)
            );
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            return null;
        }
    }
}
