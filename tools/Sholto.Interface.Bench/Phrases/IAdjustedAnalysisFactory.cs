using Sholto.App.Analysis.Analyzers;
using Sholto.App.Storage.Labelled;

namespace Sholto.Interface.Bench.Phrases;

/// <summary>Rebuilds the analysis a deck publishes for a stored track.</summary>
public interface IAdjustedAnalysisFactory
{
    /// <summary>The cached analysis with its beat and downbeat arrays regenerated from the detected grid plus the saved
    /// hand correction, as the deck does on load. A correction made against another grid version is ignored. Null when the
    /// track has no readable cached analysis.</summary>
    BasicAnalysis? Create(LabelledTrack track);
}
