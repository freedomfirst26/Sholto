namespace Sholto.Data;

/// <summary>The saved state of the first-run tour, written with <see cref="SaveTutorialProgress"/> and read back
/// with <see cref="GetTutorialProgress"/>. Equality compares <see cref="DoneChapters"/> by reference, so compare
/// the fields when testing.</summary>
/// <param name="Status">Not started, in progress, finished or declined.</param>
/// <param name="StepId">The step to resume at (e.g. <c>search.fit</c>); null when there is none.</param>
/// <param name="DoneChapters">Ids of the chapters played to the end (e.g. <c>screen</c>, <c>library</c>).</param>
public readonly record struct TutorialProgress(TutorialStatus Status, string? StepId, IReadOnlyList<string> DoneChapters);
