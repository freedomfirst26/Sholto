using Sholto.Data;

namespace Sholto.App.Glance;

/// <summary>The tracks inside the chip scope, and how many of them each crate and tag holds.</summary>
/// <param name="Rows">The scoped catalogue rows, in catalogue order.</param>
/// <param name="CrateCounts">Crate id to |scope ∩ crate|; always set: counted over the catalogue rows, so a count is what a click shows.</param>
/// <param name="TagCounts">Tag (case-insensitive key) to the scope tracks carrying it; always set, from the same rows.</param>
/// <param name="GenreCounts">Genre (case-insensitive key) to the scope tracks of that genre; always set, from the same rows; songs with no genre are not counted.</param>
public sealed record GlanceScopeResult(
    IReadOnlyList<TrackSummary> Rows,
    IReadOnlyDictionary<int, int>? CrateCounts,
    IReadOnlyDictionary<string, int>? TagCounts,
    IReadOnlyDictionary<string, int>? GenreCounts = null);
