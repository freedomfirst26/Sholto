using Sholto.App.Lifecycle;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Stages;

namespace Sholto.Host;

/// <summary>Builds the <see cref="AnalysisStack"/> around the beat analyser, with its persistent
/// stores deferred until <see cref="ILibraryDatabase.Opened"/>.</summary>
public interface IAnalysisStackFactory
{
    AnalysisStack Build(IBeatAnalyzer beats, ILibraryDatabase libraryDatabase);
}
