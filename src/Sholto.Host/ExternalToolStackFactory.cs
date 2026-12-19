using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.ToolBoundary;
using Sholto.App.BeatTracking;
using Sholto.App.BeatTracking.Weights;
using Sholto.App.ExternalTools;
using Sholto.Data;

namespace Sholto.Host;

/// <summary>
/// Builds the <see cref="ExternalToolStack"/> once at startup: reads the environment
/// for tool-path / cache-root overrides, resolves every tool's binary, and wires the
/// beat and stem steps. Beat detection is in process; its model file is checked here and reported as the "beat-model" tool. An instance (injected into <c>SholtoStackFactory</c>) rather
/// than a static, because it touches the world and happens exactly once.
///
/// The run/lookup agreement the stem workspace closure preserves is documented on
/// <see cref="ExternalToolStack"/>; the closure lives in <see cref="Build"/>, delegating to <see cref="StemWorkspaceFor"/>, and the
/// directory-name encoding in <see cref="HashPath"/>, the single place an input path
/// becomes a workspace directory.
/// </summary>
public sealed class ExternalToolStackFactory(
    IExternalToolFinderFactory finderFactory,
    IBeatModelLocator beatModel,
    IToolOutcomeFactory outcomes,
    IOptions<StemSeparationOptions> stemOptions,
    IOptions<BeatTrackerOptions> beatTracker,
    IAnalysisFolder analysisFolder,
    ILogFactory logs,
    IBackgroundCommandFactory? backgroundCommands = null,
    IBatchProcessPauser? pauser = null,
    IProcessConfiner? confiner = null) : IExternalToolStackFactory
{
    // Lowers each tool after it starts (Windows' job group); Linux's exec wrappers already did, so it composes none.
    private readonly IProcessConfiner _confiner = confiner ?? new NoProcessConfiner();
    private readonly IBackgroundCommandFactory? _backgroundCommands = backgroundCommands;
    private readonly IBatchProcessPauser? _pauser = pauser;
    private readonly ILogFactory _logs = logs;
    private readonly IAnalysisFolder _analysisFolder = analysisFolder;
    private readonly IExternalToolFinderFactory _finderFactory = finderFactory;
    private readonly IBeatModelLocator _beatModel = beatModel;
    private readonly IToolOutcomeFactory _outcomes = outcomes;
    private readonly StemSeparationOptions _stemOptions = stemOptions.Value;
    private readonly BeatTrackerOptions _beatTracker = beatTracker.Value;

    /// <summary>The name the beat model carries in the system report.</summary>
    public const string BeatModelName = "beat-model";

    public ExternalToolStack Build()
    {
        var catalog = new ExternalToolCatalog();
        var toolOptions = new ExternalToolOptionsFactory(catalog).FromEnvironment();
        var toolRunner = new ExternalToolRunner(_outcomes, _backgroundCommands, _pauser, _confiner);
        // ToolSet (Sholto.App.ExternalTools) resolves every tool's binary path once.
        // It knows nothing about per-tool output/cache layout any more — that
        // policy lives with whoever needs a deterministic work directory. The stem worker
        // is the only tool that does: StemWorkspaceFor below is handed to BOTH
        // the analysis step (so a run knows where to write) and the cache (so a
        // lookup knows where to look) — they agree on a location because they
        // share this one function, not because either reaches into the other.
        var tools = new ToolSet(toolOptions, toolRunner, catalog, _finderFactory.Create(toolOptions),
            OperatingSystem.IsLinux() ? new LinuxRealtimeAudioProbe() : new NullRealtimeAudioProbe());
        // The run/lookup agreement this closure exists to preserve (see the
        // ExternalToolStack doc) is exactly why the directory-name encoding lives
        // HERE rather than in a shared helper type: there must be exactly one
        // place that turns an input path into a workspace directory, closed
        // over by both the stem worker step and the presence probe. A second
        // copy of this encoding anywhere else is how the Sep 2026 five-day
        // silent stem loss happened.
        //
        // SHA256 (truncated to 16 hex chars) replaces the old "replace unsafe
        // chars with _" scheme: that scheme collapsed an entire absolute path
        // into a single directory component, which could exceed Linux's
        // 255-byte NAME_MAX for deep library paths, and wasn't actually
        // unique — both ' ' and '_' mapped to '_', so "/Music/My Track.mp3"
        // and "/Music/My_Track.mp3" collided into one stem folder and the
        // second track silently inherited the first's stems. A fixed-length
        // hash of the normalised absolute path has neither problem.
        //
        // Known consequence, accepted: every stem directory already on disk
        // was named by the old encoding, so this orphans the existing cache
        // and the stem worker re-runs across the library. No migration/fallback here —
        // a dual-path lookup is exactly the run/lookup disagreement above.
        //
        // The root is the user's analysis folder, read live on every call (it is
        // late-bound and can change at runtime); toolOptions.CacheRoot is no longer
        // consulted here. While no folder is in use, stem work fails closed.
        // Stems: the raw step (runs the worker unconditionally) and the cache
        // (pure filesystem query, same StemWorkspaceFor) are separate
        // components — see ToolStemAnalysisStep/StemFilePresence. Callers on
        // the "double-click to load" path get the CACHING decorator (cache hit
        // -> instant, miss -> real run); a caller like HydrateStemStateAsync,
        // which must NEVER trigger analysis for the hundreds of rows it checks
        // at startup, gets the bare StemCache instead.
        var stemCache = new StemFilePresence(StemWorkspaceFor);
        // Confirmed once, cached; shared by the step (the -d flag) and the stage (overlap decision).
        var stemDevice = new WorkerProbingStemDevice(tools.PathOrName(ExternalToolNames.StemWorker), _stemOptions.CudaProbeTimeout, _logs, _backgroundCommands, _confiner);
        var stemRaw = new ToolStemAnalysisStep(tools.For(ExternalToolNames.StemWorker), StemWorkspaceFor, stemDevice, _outcomes);
        var stems = new CachingStemAnalysisStep(stemRaw, stemCache);
        // Names the boot probe ToolSet's constructor already ran (see its own doc)
        // and reports it, rather than leaving the result thrown away after boot.
        var modelPath = _beatModel.Find();
        var check = tools.Check();
        check = check with
        {
            Tools =
            [
                .. check.Tools,
                new ToolPresence(BeatModelName, ToolCapabilities.Beats, true, modelPath, $"mkdir -p \"{Path.GetDirectoryName(_beatModel.DownloadPath)}\" && curl -fL -o \"{_beatModel.DownloadPath}\" {_beatTracker.ModelUrl}"),
            ],
        };

        return new ExternalToolStack(
            tools.PathOrName(ExternalToolNames.Ffmpeg),
            stems,
            stemCache,
            stemDevice,
            check);
    }

    /// <summary>
    /// The one place an input path becomes a stem workspace directory:
    /// <c>&lt;analysis folder&gt;/stems/&lt;hash&gt;</c>. Throws while the analysis folder
    /// is not yet in use (fail closed, no silent fallback); the existing stem catches absorb it.
    /// </summary>
    internal string StemWorkspaceFor(string inputPath) =>
        _analysisFolder.Root is { } root
            ? Path.Combine(root, "stems", HashPath(inputPath))
            : throw new InvalidOperationException("No analysis folder is in use yet, so stem work cannot locate its workspace.");

    /// <summary>
    /// Turns an input path into the fixed-length, collision-free directory-name
    /// encoding used for stem worker stem workspaces (see the run/lookup-agreement
    /// comments in <see cref="Build"/>). Internal + InternalsVisibleTo so it can be
    /// unit tested without exposing it as public API.
    /// </summary>
    internal string HashPath(string filePath) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(filePath))))[..16];
}
