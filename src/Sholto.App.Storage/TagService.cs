using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Tags;
using Sholto.App.Storage.Entities;

namespace Sholto.App.Storage;

/// <summary>All tag mutations + lookups go through this service. UI never
/// touches <see cref="SholtoDbContext"/> for tag operations directly.</summary>
internal sealed class TagService(IDbContextFactory<SholtoDbContext> factory, ITagNameNormalizer normalizer) : ITagService
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;
    private readonly ITagNameNormalizer _normalizer = normalizer;

    public event EventHandler<TagsChangedEventArgs>? TagsChanged;

    public async Task<IReadOnlyList<string>> GetTagsForTrackAsync(Guid trackId, CancellationToken ct)
    {
        await using var db = _factory.CreateDbContext();
        return await db.TrackTags
            .AsNoTracking()
            .Where(tt => tt.TrackId == trackId)
            .OrderBy(tt => tt.Tag.Name)
            .Select(tt => tt.Tag.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> GetTagsByTrackAsync()
    {
        await using var db = _factory.CreateDbContext();
        var rows = await db.TrackTags.AsNoTracking()
            .OrderBy(tt => tt.Tag.Name)
            .Select(tt => new { tt.TrackId, tt.Tag.Name })
            .ToListAsync();
        return rows
            .GroupBy(x => x.TrackId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.Name).ToList());
    }

    public async Task<AddTagResult> AddTagAsync(Guid trackId, string raw, CancellationToken ct)
    {
        var normalized = _normalizer.Normalize(raw);
        if (normalized is null)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new AddTagResult(AddTagOutcome.RejectedEmpty, null);
            return new AddTagResult(AddTagOutcome.RejectedTooLong, null);
        }

        await using var db = _factory.CreateDbContext();

        // Guard against rows whose TrackId never got hydrated (e.g. path drift
        // between TrackScanner output and Tracks.Path). Without this the join
        // insert below blows up with a FOREIGN KEY constraint failed.
        bool trackExists = await db.Tracks.AnyAsync(t => t.Id == trackId, ct);
        if (!trackExists)
            return new AddTagResult(AddTagOutcome.RejectedTrackNotFound, null);

        int currentCount = await db.TrackTags.CountAsync(tt => tt.TrackId == trackId, ct);
        if (currentCount >= ITagService.MaxTagsPerTrack)
            return new AddTagResult(AddTagOutcome.RejectedLimitReached, null);

        var existingTag = await db.Tags.FirstOrDefaultAsync(t => t.Name == normalized, ct);
        if (existingTag is null)
        {
            existingTag = new Tag { Name = normalized, CreatedAt = DateTime.UtcNow };
            db.Tags.Add(existingTag);
            await db.SaveChangesAsync(ct);
        }

        bool alreadyJoined = await db.TrackTags.AnyAsync(
            tt => tt.TrackId == trackId && tt.TagId == existingTag.Id, ct);
        if (alreadyJoined)
            return new AddTagResult(AddTagOutcome.AlreadyPresent, existingTag.Name);

        db.TrackTags.Add(new TrackTag { TrackId = trackId, TagId = existingTag.Id });
        await db.SaveChangesAsync(ct);

        TagsChanged?.Invoke(this, new TagsChangedEventArgs(trackId, currentCount + 1));
        return new AddTagResult(AddTagOutcome.Added, existingTag.Name);
    }

    public async Task<AddTagResult> CreateTagAsync(string raw, CancellationToken ct)
    {
        var normalized = _normalizer.Normalize(raw);
        if (normalized is null)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new AddTagResult(AddTagOutcome.RejectedEmpty, null);
            return new AddTagResult(AddTagOutcome.RejectedTooLong, null);
        }

        await using var db = _factory.CreateDbContext();
        var existing = await db.Tags.FirstOrDefaultAsync(t => t.Name == normalized, ct);
        if (existing is not null) return new AddTagResult(AddTagOutcome.AlreadyPresent, existing.Name);

        db.Tags.Add(new Tag { Name = normalized, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync(ct);
        return new AddTagResult(AddTagOutcome.Added, normalized);
    }

    public async Task RemoveTagAsync(Guid trackId, string name, CancellationToken ct)
    {
        var normalized = _normalizer.Normalize(name);
        if (normalized is null) return;

        await using var db = _factory.CreateDbContext();
        var tag = await db.Tags.FirstOrDefaultAsync(t => t.Name == normalized, ct);
        if (tag is null) return;

        var join = await db.TrackTags.FirstOrDefaultAsync(
            tt => tt.TrackId == trackId && tt.TagId == tag.Id, ct);
        if (join is null) return;

        db.TrackTags.Remove(join);
        await db.SaveChangesAsync(ct);

        int newCount = await db.TrackTags.CountAsync(tt => tt.TrackId == trackId, ct);
        TagsChanged?.Invoke(this, new TagsChangedEventArgs(trackId, newCount));
    }

    /// <summary>The most-used tags, for the empty-query "here's what you can search
    /// for" preview. Ordered by track count desc, then name.</summary>
    public async Task<IReadOnlyList<TagSearchHit>> TopTagsAsync(int limit, CancellationToken ct)
    {
        await using var db = _factory.CreateDbContext();
        return await db.Tags.AsNoTracking()
            .OrderByDescending(t => t.TrackTags.Count)
            .ThenBy(t => t.Name)
            .Select(t => new TagSearchHit(t.Name, t.TrackTags.Count))
            .Take(limit)
            .ToListAsync(ct);
    }

    /// <summary>Hits for an explicit set of tag names, for callers that already
    /// know which tags they want to show (e.g. a recently-used list) but still
    /// need each tag's track count. Names that no longer exist are skipped.</summary>
    public async Task<IReadOnlyList<TagSearchHit>> HitsForNamesAsync(IReadOnlyCollection<string> names, CancellationToken ct)
    {
        if (names.Count == 0) return Array.Empty<TagSearchHit>();

        await using var db = _factory.CreateDbContext();
        var wanted = names.ToList();
        return await db.Tags.AsNoTracking()
            .Where(t => wanted.Contains(t.Name))
            .Select(t => new TagSearchHit(t.Name, t.TrackTags.Count))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> AutocompleteAsync(string prefix, int limit, CancellationToken ct)
    {
        await using var db = _factory.CreateDbContext();
        var normalized = (prefix ?? "").Trim();
        IQueryable<Tag> q = db.Tags.AsNoTracking().OrderBy(t => t.Name);
        if (normalized.Length > 0)
            q = q.Where(t => EF.Functions.Like(t.Name, $"{normalized}%"));
        return await q.Take(limit).Select(t => t.Name).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TagSearchHit>> SearchTagsAsync(string query, int limit, CancellationToken ct)
    {
        var trimmed = (query ?? "").Trim();
        if (trimmed.Length == 0) return Array.Empty<TagSearchHit>();

        await using var db = _factory.CreateDbContext();
        var prefix = await db.Tags.AsNoTracking()
            .Where(t => EF.Functions.Like(t.Name, $"{trimmed}%"))
            .OrderBy(t => t.Name)
            .Select(t => new TagSearchHit(t.Name, t.TrackTags.Count))
            .Take(limit)
            .ToListAsync(ct);

        if (prefix.Count >= limit) return prefix;

        var seen = new HashSet<string>(prefix.Select(h => h.Name), StringComparer.OrdinalIgnoreCase);
        var substring = await db.Tags.AsNoTracking()
            .Where(t => EF.Functions.Like(t.Name, $"%{trimmed}%") &&
                        !EF.Functions.Like(t.Name, $"{trimmed}%"))
            .OrderBy(t => t.Name)
            .Select(t => new TagSearchHit(t.Name, t.TrackTags.Count))
            .Take(limit - prefix.Count)
            .ToListAsync(ct);

        return prefix.Concat(substring.Where(h => !seen.Contains(h.Name))).ToList();
    }

    public async Task<IReadOnlyList<Guid>> GetTrackIdsForTagAsync(string name, CancellationToken ct)
    {
        var normalized = _normalizer.Normalize(name);
        if (normalized is null) return Array.Empty<Guid>();

        await using var db = _factory.CreateDbContext();
        return await db.TrackTags
            .AsNoTracking()
            .Where(tt => tt.Tag.Name == normalized)
            .Select(tt => tt.TrackId)
            .ToListAsync(ct);
    }
}
