using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.BeatTracking.Weights;

namespace Sholto.App.BeatTracking;

/// <summary>The built-in beat tracker and the locator that says whether its model file is on disk.</summary>
public sealed record BeatTrackingStack(IBeatAnalyzer Analyzer, IBeatModelLocator Locator);
