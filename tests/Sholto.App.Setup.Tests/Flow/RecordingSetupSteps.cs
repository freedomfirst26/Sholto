using Sholto.App.GpuPack;
using Sholto.App.Setup.AppMenu;
using Sholto.App.Setup.Dependencies;
using Sholto.App.Setup.Gpu;
using Sholto.App.Setup.Realtime;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Verification;

namespace Sholto.App.Setup.Tests.Flow;

/// <summary>Every step <see cref="Sholto.App.Setup.Flow.SetupFlow"/> calls, faked in one object so all calls land in
/// one ordered <see cref="Log"/> ("guard", "find", "folder", "runtime", "gpu", "realtime", "menu", "launch", "stems",
/// "report", "status", "pins"). Results are settable; the defaults are the happy path.</summary>
public sealed class RecordingSetupSteps(InstallLayout layout) : IReleaseFinder, IInstallLayoutFactory, IRunningAppGuard,
    IAppFolderInstaller, IRuntimeDependencies, IGpuPackInstaller, IRealtimeGroupOffer, IAppMenuEntry, IAppLauncher,
    IStemSelfTest, IGpuPinChecker
{
    private readonly InstallLayout _layout = layout;
    private readonly List<string> _log = [];

    public IReadOnlyList<string> Log => _log;
    public bool Running { get; set; }
    public ReleaseAsset? Release { get; set; } = new("v1.5.0", new Uri("https://example.invalid/sholto-linux-x64.tar.gz"));
    public bool FolderInstalls { get; set; } = true;
    public bool RuntimeReady { get; set; } = true;
    public GpuPackOutcome GpuOutcome { get; set; } = GpuPackOutcome.Installed;
    public SelfTestResult StemResult { get; set; } = new(true, "sholto-stems — self-test ok (cpu)");
    public bool PinsMatch { get; set; } = true;
    public string? RequestedDir { get; private set; }
    public string? RequestedTag { get; private set; }
    public bool? GpuSkip { get; private set; }
    public string? StemsAppDir { get; private set; }

    public InstallLayout Create(string? dir)
    {
        RequestedDir = dir;
        return _layout;
    }

    public bool IsRunningFrom(InstallLayout layout)
    {
        _log.Add("guard");
        return Running;
    }

    public Task<ReleaseAsset?> FindAsync(string? tag, CancellationToken ct)
    {
        _log.Add("find");
        RequestedTag = tag;
        return Task.FromResult(Release);
    }

    Task<bool> IAppFolderInstaller.InstallAsync(ReleaseAsset asset, InstallLayout layout, CancellationToken ct)
    {
        _log.Add("folder");
        if (FolderInstalls)
        {
            Directory.CreateDirectory(layout.AppDir);
            File.WriteAllText(layout.AppExecutable, "");
        }
        return Task.FromResult(FolderInstalls);
    }

    public bool Install()
    {
        _log.Add("runtime");
        return RuntimeReady;
    }

    Task<GpuPackOutcome> IGpuPackInstaller.InstallAsync(bool skip, CancellationToken ct)
    {
        _log.Add("gpu");
        GpuSkip = skip;
        return Task.FromResult(GpuOutcome);
    }

    public string Status()
    {
        _log.Add("status");
        return "GPU pack not installed";
    }

    public void Offer() => _log.Add("realtime");

    public void Report() => _log.Add("report");

    public void Write(InstallLayout layout) => _log.Add("menu");

    public void Launch(InstallLayout layout) => _log.Add("launch");

    public SelfTestResult Run(string appDir)
    {
        _log.Add("stems");
        StemsAppDir = appDir;
        return StemResult;
    }

    public Task<bool> CheckAsync(GpuPackOs os, CancellationToken ct)
    {
        _log.Add("pins");
        return Task.FromResult(PinsMatch);
    }
}
