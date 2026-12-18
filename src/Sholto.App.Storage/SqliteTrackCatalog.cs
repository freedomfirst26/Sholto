using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Catalog;
using EfTrack = Sholto.App.Storage.Entities.Track;
using LibTrack = Sholto.App.Library.Track;

namespace Sholto.App.Storage;

/// <summary>Track catalog backed by the <c>Tracks</c> table. Short-lived context per call.</summary>
internal sealed class SqliteTrackCatalog(IDbContextFactory<SholtoDbContext> factory) : ITrackCatalog
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    public async Task<TrackUpsertResult> UpsertAsync(IReadOnlyList<LibTrack> tracks)
    {
        await using var db = _factory.CreateDbContext();

        var newPaths = new List<string>();
        foreach (var t in tracks)
        {
            var info = new FileInfo(t.FilePath);
            if (!info.Exists) continue;
            long size = info.Length;
            long mtime = new DateTimeOffset(info.LastWriteTimeUtc).ToUnixTimeSeconds();

            var existing = await db.Tracks.FirstOrDefaultAsync(x => x.Path == t.FilePath);
            if (existing is null)
            {
                newPaths.Add(t.FilePath);
                db.Tracks.Add(new EfTrack
                {
                    Path = t.FilePath,
                    Title = t.Title,
                    Artist = t.Artist,
                    Genre = t.Genre,
                    Rating = Math.Clamp(t.Rating, 0, 5),
                    FileSize = size,
                    FileMtime = mtime,
                    DurationSecs = t.Duration.TotalSeconds,
                });
            }
            else
            {
                existing.Title = t.Title;
                existing.Artist = t.Artist;
                existing.Genre = t.Genre;
                // The file's own rating fills a gap only; one set here is never overwritten by a scan.
                if (existing.Rating == 0 && t.Rating > 0) existing.Rating = Math.Clamp(t.Rating, 0, 5);
                existing.FileSize = size;
                existing.FileMtime = mtime;
                existing.DurationSecs = t.Duration.TotalSeconds;
            }
        }
        await db.SaveChangesAsync();

        var stored = await db.Tracks.AsNoTracking()
            .Select(t => new { t.Path, t.Id, t.Rating })
            .ToListAsync();
        var pathToId = stored.ToDictionary(x => x.Path, x => x.Id);
        var pathToRating = stored.ToDictionary(x => x.Path, x => x.Rating);

        var newIds = newPaths
            .Where(pathToId.ContainsKey)
            .Select(p => pathToId[p])
            .ToList();

        return new TrackUpsertResult(pathToId, newIds, pathToRating);
    }

    public async Task<IReadOnlyList<CatalogTrack>> ListAsync()
    {
        await using var db = _factory.CreateDbContext();
        var rows = await db.Tracks.AsNoTracking()
            .Select(t => new { t.Id, t.Path, t.Title, t.Artist, t.Genre, t.Rating, t.DurationSecs })
            .ToListAsync();
        return rows
            .Select(r => new CatalogTrack(r.Id, new LibTrack(r.Path, r.Title, r.Artist, TimeSpan.FromSeconds(r.DurationSecs), r.Genre, r.Rating)))
            .ToList();
    }

    public async Task SetRatingAsync(Guid trackId, int rating)
    {
        await using var db = _factory.CreateDbContext();
        var value = Math.Clamp(rating, 0, 5);
        await db.Tracks.Where(t => t.Id == trackId).ExecuteUpdateAsync(s => s.SetProperty(t => t.Rating, value));
    }
}
