namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>One change point found by <see cref="PhraseSectionAnalyzer"/>, and where snapping put it.</summary>
/// <param name="Bar">The bar of the novelty peak, counted from the grid's first downbeat.</param>
/// <param name="Strength">The novelty at that bar.</param>
/// <param name="SnappedBar">The phrase line it was snapped onto, or -1 when no line was in reach or the line fell outside the audible track (no cut was made).</param>
public readonly record struct PhraseChangePoint(int Bar, float Strength, int SnappedBar);
