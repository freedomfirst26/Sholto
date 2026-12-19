using System.Runtime.Versioning;
using Sholto.App.ExternalTools;
using Sholto.App.GpuPack;
using Sholto.App.Setup;
using Sholto.App.Setup.AppMenu;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Dependencies;
using Sholto.App.Setup.Downloads;
using Sholto.App.Setup.Flow;
using Sholto.App.Setup.Gpu;
using Sholto.App.Setup.Output;
using Sholto.App.Setup.Paths;
using Sholto.App.Setup.Processes;
using Sholto.App.Setup.Realtime;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Verification;

namespace Sholto.Setup.Cli;

/// <summary>
/// The only place that picks Linux or Windows leaves. Everything else (the flow, the downloader, the GPU pack
/// installer, the self-test) is the same class on both OSes. One <see cref="HttpClient"/> serves every download and
/// the GitHub API; its timeout is infinite because <see cref="VerifiedDownloader"/> owns stall detection.
/// <paramref name="interactive"/> says a person is at a terminal (stdin not redirected, <c>CI</c> unset); the
/// console may ask only then, and never under <c>--yes</c>.
/// </summary>
public sealed class SetupFlowFactory(
    SetupOptions options,
    HttpClient http,
    IInstallLayoutFactory layouts,
    TextWriter output,
    TextReader input,
    bool interactive) : ISetupFlowFactory
{
    private const string LinuxLimitsDir = "/etc/security/limits.d";
    private const string LinuxGroupFile = "/etc/group";
    private const string LinuxProcSelfStatus = "/proc/self/status";
    private const string ApplicationsFolder = "applications";
    private const string WindowsEnvironmentKey = "Environment";
    private const string WindowsExecutableSuffix = ".exe";

    private readonly SetupOptions _options = options;
    private readonly HttpClient _http = http;
    private readonly IInstallLayoutFactory _layouts = layouts;
    private readonly TextWriter _output = output;
    private readonly TextReader _input = input;
    private readonly bool _interactive = interactive;

    public ISetupFlow Create(SetupRequest request)
    {
        var canAsk = _interactive && !request.AssumeYes;
        return OperatingSystem.IsWindows() ? Windows(canAsk) : Linux(canAsk);
    }

    private ISetupFlow Linux(bool canAsk)
    {
        var console = new SetupConsole(_output, _input, new SetupGlyphs("✓", "·", "✗"), canAsk);
        var runner = new ProcessRunner();
        var finder = new ExternalToolFinder(new ExternalToolOptionsFactory(new ExternalToolCatalog()).FromEnvironment());
        var userName = Environment.UserName;
        var leaves = new Leaves(
            new RunningAppGuard(new SystemProcessList(), windows: false),
            new LinuxRuntimeDependencies(runner, finder, console, _options),
            new LinuxRealtimeGroupOffer(new PipeWireRealtimeGroup(LinuxLimitsDir),
                new LinuxGroupMembership(LinuxGroupFile, LinuxProcSelfStatus, userName), runner, console, userName),
            new LinuxDesktopEntry(new DesktopEntryFactory(_options), runner, finder,
                Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData), ApplicationsFolder)),
            new AppLauncher(new ProcessEnvironmentPath()),
            _options.LinuxArchive,
            ExternalToolNames.StemWorker);
        return Flow(console, runner, leaves, GpuPackOs.Linux);
    }

    [SupportedOSPlatform("windows")]
    private ISetupFlow Windows(bool canAsk)
    {
        var console = new SetupConsole(_output, _input, new SetupGlyphs("[ok]", "-", "[x]"), canAsk);
        var runner = new ProcessRunner();
        var path = new WindowsEnvironmentPath();
        var leaves = new Leaves(
            new RunningAppGuard(new SystemProcessList(), windows: true),
            new WindowsRuntimeDependencies(runner,
                new WindowsFfmpegLocator(Folder(Environment.SpecialFolder.LocalApplicationData), _options),
                new WindowsUserPathEditor(WindowsEnvironmentKey, new UserPathEntries(), new WindowsSettingChangeBroadcaster()),
                path, console, _options),
            new NullRealtimeGroupOffer(),
            new WindowsStartMenuShortcut(Folder(Environment.SpecialFolder.Programs), _options),
            new AppLauncher(path),
            _options.WindowsArchive,
            ExternalToolNames.StemWorker + WindowsExecutableSuffix);
        return Flow(console, runner, leaves, GpuPackOs.Windows);
    }

    private ISetupFlow Flow(ISetupConsole console, IProcessRunner runner, Leaves leaves, GpuPackOs os)
    {
        var downloader = new VerifiedDownloader(_http, console, _options);
        var zip = new ZipEntryExtractor(new GlobRegexFactory());
        var manifest = new GpuPackManifestFactory().Create(new GpuPackManifestResource().Read());
        var gpu = new GpuPackInstaller(manifest, manifest.For(os), new GpuPackFolderFactory().Create(manifest),
            new NvidiaSmiDriverProbe(runner, _options), downloader, zip, console);

        return new SetupFlow(
            new GitHubReleaseFinder(_http, console, _options, leaves.Archive),
            _layouts,
            leaves.Guard,
            new AppFolderInstaller(downloader, zip, new TarGzExtractor(), console, _options),
            leaves.Runtime,
            gpu,
            leaves.Realtime,
            leaves.Menu,
            leaves.Launcher,
            new StemSelfTest(runner, console, _options, leaves.StemWorkerFileName),
            new GpuPinChecker(manifest, downloader, zip, console),
            console);
    }

    private string Folder(Environment.SpecialFolder folder) =>
        Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);

    /// <summary>The steps that differ per OS, and the names that go with them.</summary>
    private sealed record Leaves(
        IRunningAppGuard Guard,
        IRuntimeDependencies Runtime,
        IRealtimeGroupOffer Realtime,
        IAppMenuEntry Menu,
        IAppLauncher Launcher,
        string Archive,
        string StemWorkerFileName);
}
