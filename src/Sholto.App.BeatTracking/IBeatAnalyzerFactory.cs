using Microsoft.Extensions.Options;

using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.BeatTracking;

public interface IBeatAnalyzerFactory
{
    /// <summary>Wires the whole tracker: kernels, network loader, front end and the analyser.</summary>
    BeatTrackingStack Create(IOptions<BeatTrackerOptions> options, IDetectedBeatsFactory detected, IBatchRunContext batch, IBackgroundWork background);
}
