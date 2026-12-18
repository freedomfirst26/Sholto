using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;

namespace Sholto.App.Analysis.Stems;

/// <summary>Handed to the stem worker by <c>StemAnalysisStage</c>. The worker marks the stems step Complete the
/// moment it exits, but the stage still has to decode the four stem files and build the vocal map, so this turns
/// that Complete into "Running, loading stems"; the stage marks it Complete itself when it is really done.
/// Everything else passes through.</summary>
public sealed class StemLoadingReporter(IAnalysisReporter inner) : IAnalysisReporter
{
    private readonly IAnalysisReporter _inner = inner;

    public event Action<AnalysisReport>? Updated
    {
        add => _inner.Updated += value;
        remove => _inner.Updated -= value;
    }

    public AnalysisReport ReportFor(string filePath) => _inner.ReportFor(filePath);

    public void Running(string filePath, string stepName, double progress = 0, string? message = null) =>
        _inner.Running(filePath, stepName, progress, message);

    public void Complete(string filePath, string stepName, string? message = null)
    {
        if (stepName == AnalysisSteps.Stems)
            _inner.Running(filePath, stepName, 1.0, AnalysisSteps.StemsLoadingMessage);
        else
            _inner.Complete(filePath, stepName, message);
    }

    public void Failed(string filePath, string stepName, string message) => _inner.Failed(filePath, stepName, message);

    public void Cancelled(string filePath, string stepName) => _inner.Cancelled(filePath, stepName);
}
