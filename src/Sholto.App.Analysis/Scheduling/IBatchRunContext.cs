namespace Sholto.App.Analysis.Scheduling;

/// <summary>Marks the asynchronous flow of a whole-library (batch) analysis, so the tool processes it starts can be told
/// apart from the ones the track just loaded onto a deck starts. The mark follows the awaits and the tasks the flow starts.</summary>
public interface IBatchRunContext
{
    bool InBatch { get; }

    /// <summary>Marks the current flow as batch until the result is disposed.</summary>
    IDisposable Enter();
}
