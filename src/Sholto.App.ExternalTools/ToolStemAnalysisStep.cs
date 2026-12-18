using Sholto.App.Analysis;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.ToolBoundary;

namespace Sholto.App.ExternalTools;

/// <summary>
/// Runs <c>stem worker</c> on a track to split it into 4 stems (vocals / drums / bass / other),
/// UNCONDITIONALLY — every call runs the separator. Caching is not this type's
/// concern: it moved out to the <see cref="CachingStemAnalysisStep"/> decorator and
/// the <see cref="StemFilePresence"/> it queries, which is also the honest place a
/// caller asks "is this already done" without triggering a run (see that type's
/// comment). Composed together at the root, this type is never handed to a caller
/// undecorated in the real app.
///
/// Progress is reported through an <see cref="AnalysisReporter"/> using the step name
/// <see cref="AnalysisSteps.Stems"/> — UI code can show a per-track progress chip by listening to
/// the reporter.
///
/// A run is slow (~30–180 s on CPU). The worker (<c>sholto-stems</c>) sits beside the Sholto executable
/// and is shipped with it.
/// </summary>
public sealed class ToolStemAnalysisStep(IExternalTool tool, Func<string, string> workspaceFor, IStemDevice device, IToolOutcomeFactory outcomes)
    : ExternalToolAnalysisStep(tool), IStemAnalysisStep
{
    private readonly IStemDevice _device = device;
    private readonly IToolOutcomeFactory _outcomes = outcomes;

    public override string StepName => AnalysisSteps.Stems;

    // Where this track's stems get written — the same function the composition
    // root hands to StemFilePresence, so a run's output lands exactly where the
    // cache will later look for it. This type owns none of that policy; it only
    // calls the function it was given.
    private readonly Func<string, string> _workspaceFor = workspaceFor;

    /// <summary>
    /// Run stem worker on <paramref name="filePath"/> and return the resulting stem
    /// paths. Always runs — no cache check. Callers that want cache short-
    /// circuiting go through <see cref="CachingStemAnalysisStep"/> instead.
    /// </summary>
    public async Task<StemPaths> AnalyzeAsync(
        string filePath,
        IAnalysisReporter reporter,
        CancellationToken ct = default)
    {
        var workDir = _workspaceFor(filePath);
        var paths = new StemPaths(workDir);

        // StemWorkerTool gets the expected paths by value (computed just above) rather
        // than a back-reference to this analyser. Tool.RunAsync ensures workDir
        // exists before running — filesystem policy for THAT lives there, not here.
        var device = await _device.ResolveAsync(ct);
        var outcome = await Tool.RunAsync(
            new Sholto.App.ExternalTools.StemWorkerTool(paths, device, _outcomes), new ToolInput(filePath, workDir), reporter, ct);
        if (!outcome.IsSuccess)
            throw new InvalidOperationException(outcome.Reason);

        return outcome.Value!;
    }
}
