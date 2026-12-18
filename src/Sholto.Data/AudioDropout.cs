namespace Sholto.Data;

/// <summary>The audio just tore: a dropout (xrun) was detected. A fact, not state: published once per dropout (dropouts seen
/// within the merge window of an earlier one are folded into it) and never replayed to a late subscriber.</summary>
/// <param name="At">When it was detected (UTC).</param>
/// <param name="Source">The first thing to notice it.</param>
/// <param name="Lookback">How long before <paramref name="At"/> it may have happened: the detector polls, so it only knows the dropout fell in this window.</param>
public readonly record struct AudioDropout(DateTimeOffset At, DropoutSource Source, TimeSpan Lookback) : IEvent;
