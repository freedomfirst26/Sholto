using Sholto.App.GpuPack;
using Sholto.App.Setup.AppMenu;
using Sholto.App.Setup.Dependencies;
using Sholto.App.Setup.Gpu;
using Sholto.App.Setup.Output;
using Sholto.App.Setup.Realtime;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Verification;

namespace Sholto.App.Setup.Flow;

/// <summary>
/// The installer's rules, once for both OSes: refuse to replace a running Sholto; skip the download when the
/// version file already names the release and Sholto is there; write the app-menu entry always; write the version
/// file only after the runtime tools succeeded (so a failed tools step is retried by the next run); a GPU pack
/// failure is never fatal; launch last.
/// </summary>
public sealed class SetupFlow(
    IReleaseFinder finder,
    IInstallLayoutFactory layouts,
    IRunningAppGuard guard,
    IAppFolderInstaller folder,
    IRuntimeDependencies runtime,
    IGpuPackInstaller gpu,
    IRealtimeGroupOffer realtime,
    IAppMenuEntry menu,
    IAppLauncher launcher,
    IStemSelfTest stems,
    IGpuPinChecker pins,
    ISetupConsole console) : ISetupFlow
{
    private readonly IReleaseFinder _finder = finder;
    private readonly IInstallLayoutFactory _layouts = layouts;
    private readonly IRunningAppGuard _guard = guard;
    private readonly IAppFolderInstaller _folder = folder;
    private readonly IRuntimeDependencies _runtime = runtime;
    private readonly IGpuPackInstaller _gpu = gpu;
    private readonly IRealtimeGroupOffer _realtime = realtime;
    private readonly IAppMenuEntry _menu = menu;
    private readonly IAppLauncher _launcher = launcher;
    private readonly IStemSelfTest _stems = stems;
    private readonly IGpuPinChecker _pins = pins;
    private readonly ISetupConsole _console = console;

    public async Task<int> InstallAsync(SetupRequest request, CancellationToken ct)
    {
        _console.Heading("Sholto — install");
        var layout = _layouts.Create(request.Dir);
        if (_guard.IsRunningFrom(layout))
        {
            _console.Warn($"Sholto is running from {layout.AppDir} - close Sholto and run this again.");
            return SetupExitCodes.Failed;
        }

        var asset = await _finder.FindAsync(request.Tag, ct);
        if (asset is null) return SetupExitCodes.Failed;

        var current = InstalledTag(layout) == asset.Tag && File.Exists(layout.AppExecutable);
        var toolsReady = true;
        if (current)
        {
            _console.Info($"{asset.Tag} is already installed in {layout.AppDir}");
        }
        else
        {
            _console.Info($"downloading {asset.Tag} into {layout.AppDir}");
            if (!await _folder.InstallAsync(asset, layout, ct)) return SetupExitCodes.Failed;
            toolsReady = await ToolsAsync(request, ct);
        }

        _menu.Write(layout);

        if (!toolsReady)
        {
            _console.Warn("Sholto is installed, but its tools are not ready (see above). Fix the problem, then run: "
                          + $"{layout.SetupExecutable} deps");
            return SetupExitCodes.Failed;
        }

        if (!current) File.WriteAllText(layout.VersionFile, asset.Tag + "\n");

        _console.Ok($"done: {layout.AppExecutable}");
        _console.Info($"Next time, open Sholto from your app menu, or run: {layout.AppExecutable}");
        if (!request.NoRun) _launcher.Launch(layout);
        return SetupExitCodes.Ok;
    }

    public async Task<int> DepsAsync(SetupRequest request, CancellationToken ct)
    {
        _console.Heading("Sholto — runtime dependencies");
        return await ToolsAsync(request, ct) ? SetupExitCodes.Ok : SetupExitCodes.Failed;
    }

    public Task<int> VerifyAsync(SetupRequest request, string appDir, CancellationToken ct)
    {
        _console.Heading("Sholto — verify");
        var exit = SetupExitCodes.Ok;
        var result = _stems.Run(appDir);
        if (result.Ok)
        {
            _console.Ok($"stems working  ({result.Detail}) — test separation produced 4 stems");
        }
        else if (request.NoStems)
        {
            _console.Info($"stems not working  ({result.Detail}) — fine with --no-stems, stems are off");
        }
        else
        {
            _console.Warn($"stems NOT working  ({result.Detail}) — stems will be missing");
            exit = SetupExitCodes.Failed;
        }

        _realtime.Report();
        _console.Info(_gpu.Status());
        return Task.FromResult(exit);
    }

    public async Task<int> CheckPinsAsync(GpuPackOs os, CancellationToken ct) =>
        await _pins.CheckAsync(os, ct) ? SetupExitCodes.Ok : SetupExitCodes.Failed;

    /// <summary>The deps step without its heading: runtime tools, then the GPU pack (any outcome is fine), then the
    /// real-time offer. True when the runtime tools succeeded.</summary>
    private async Task<bool> ToolsAsync(SetupRequest request, CancellationToken ct)
    {
        var ready = _runtime.Install();
        await _gpu.InstallAsync(request.NoGpu, ct);
        _realtime.Offer();
        _console.Ok("Done.");
        return ready;
    }

    private string? InstalledTag(InstallLayout layout)
    {
        if (!File.Exists(layout.VersionFile)) return null;
        return File.ReadLines(layout.VersionFile).FirstOrDefault()?.Trim();
    }
}
