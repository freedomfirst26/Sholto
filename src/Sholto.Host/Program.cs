using Avalonia;
using Avalonia.Threading;
using System;
using System.Reflection;
using Sholto.Data;

namespace Sholto.Host;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Crash logging first, so nothing that throws during start-up goes unrecorded. The UI thread's dispatcher
        // is attached only after Avalonia's platform setup: reading Dispatcher.UIThread any earlier would fix a
        // null dispatcher for the whole process.
        var crashLogs = new CrashLogLocatorFactory().AppData();
        new CrashLogNotice(crashLogs, Console.Out).Announce();
        var crashSources = new CrashSources();
        new CrashHook(crashSources,
            new CrashLogWriter(crashLogs, new CrashAppVersion(Assembly.GetEntryAssembly()), TimeProvider.System),
            Console.Error).Install();

        IRenderingModeOrderFactory orderFactory = new RenderingModeOrderFactory();
        var renderingModes = orderFactory.Create(Environment.GetEnvironmentVariable("SHOLTO_RENDERER"));
        BuildAvaloniaApp(renderingModes)
            .AfterPlatformServicesSetup(_ => crashSources.AttachUiThread(Dispatcher.UIThread))
            .StartWithClassicDesktopLifetime(args);
    }

    // Framework-forced entry point (the Avalonia designer calls it): default rendering order.
    public static AppBuilder BuildAvaloniaApp() => BuildAvaloniaApp(new RenderingModeOrderFactory().Create(null));

    // Static only because Main (forced) is static.
    private static AppBuilder BuildAvaloniaApp(X11RenderingMode[] renderingModes)
        // The entry point picks the world: LiveEntities = real FLX4, real window,
        // real view model. Avalonia's Configure<TApp>(Func<TApp>) overload is what
        // lets App take constructor dependencies at all — see ISholtoEntities.
        //
        // AppStackFactory.Create() composes SholtoStackFactory and runs Build() inside this factory lambda — BEFORE
        // Initialize() and OnFrameworkInitializationCompleted, ahead of even
        // StartWithClassicDesktopLifetime's own setup. Avalonia's docs say nothing
        // here may touch Avalonia types or expect a SynchronizationContext; every
        // leaf SholtoStack builds was checked against that rule — see its class doc.
        => AppBuilder.Configure(() => new Sholto.Interface.MainUI.App(new SholtoStartup(new AppStackFactory().Create())))
            .UsePlatformDetect()
            // No Vulkan by default: a Vulkan driver hang never throws, so Avalonia never falls back and the
            // window stays blank (seen on v1.4.0, NVIDIA RTX 3070, GPU memory nearly full). Opt in with
            // SHOLTO_RENDERER=vulkan. Egl first because Avalonia's default { Glx, Software } often silently
            // falls back to Software on NVIDIA proprietary.
            .With(new X11PlatformOptions
            {
                RenderingMode = renderingModes,
            })
            // Skia's GPU resource cache defaults to 28 MB; a deck's baked waveform bitmap
            // larger than half of that is drawn tiled and re-uploaded every frame. The
            // ceiling comes from RenderingOptions (see there for the numbers).
            // Only the rendering ceiling is read here, so its options get a stateless console log factory of
            // their own; the app's one is built in AppStackFactory.Create.
            .With(new SkiaOptions
            {
                MaxGpuResourceSizeBytes = new SholtoOptions(new ConsoleLogFactory(Console.Out)).Rendering.Value.MaxGpuResourceSizeBytes,
            })
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
