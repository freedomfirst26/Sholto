using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.Interface.Bench.Phrases;

/// <summary>Keeps the trace of the latest analysis, so the command can read what the analyser saw.</summary>
public sealed class PhraseTraceRecorder : IPhraseSectionObserver
{
    private PhraseSectionTrace? _latest;

    public void Observe(PhraseSectionTrace trace) => _latest = trace;

    /// <summary>The trace recorded since the last call, or null if the analyser reported none; forgets it.</summary>
    public PhraseSectionTrace? Take()
    {
        var trace = _latest;
        _latest = null;
        return trace;
    }
}
