using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Markers;
using Sholto.App.Storage.Entities;

namespace Sholto.App.Storage;

/// <summary>The cue point stored as the track's single <see cref="MarkerKind.Cue"/> <see cref="Marker"/>.
/// Short-lived contexts per call.</summary>
internal sealed class CuePointService(IDbContextFactory<SholtoDbContext> factory) : ICuePointStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    public async Task<double?> GetAsync(Guid trackId)
    {
        await using var db = _factory.CreateDbContext();
        var rows = await db.Markers
            .AsNoTracking()
            .Where(m => m.TrackId == trackId && m.Kind == MarkerKind.Cue)
            .OrderByDescending(m => m.Id)
            .Select(m => m.PositionSecs)
            .Take(1)
            .ToListAsync();
        return rows.Count == 0 ? null : rows[0];
    }

    public async Task SetAsync(Guid trackId, double positionSec)
    {
        await using var db = _factory.CreateDbContext();
        var old = await db.Markers
            .Where(m => m.TrackId == trackId && m.Kind == MarkerKind.Cue)
            .ToListAsync();
        db.Markers.RemoveRange(old);
        db.Markers.Add(new Marker
        {
            TrackId = trackId,
            PositionSecs = positionSec,
            Kind = MarkerKind.Cue,
            CreatedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
    }
}
