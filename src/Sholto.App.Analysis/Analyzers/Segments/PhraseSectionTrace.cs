namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>What <see cref="PhraseSectionAnalyzer"/> saw on its way to the sections, for tools that measure it.</summary>
/// <param name="StartBar">The first audible bar (leading silence trimmed); <paramref name="Novelty"/>[0] is this bar.</param>
/// <param name="Novelty">The novelty of each audible bar from <paramref name="StartBar"/>.</param>
/// <param name="Changes">Every change point, in bar order, with the line it snapped to.</param>
/// <param name="Phrases">The phrase grid the changes were snapped onto.</param>
public sealed record PhraseSectionTrace(
    int StartBar,
    IReadOnlyList<float> Novelty,
    IReadOnlyList<PhraseChangePoint> Changes,
    PhraseGrid Phrases);
