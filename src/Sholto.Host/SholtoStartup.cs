using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Sholto.Data;
using Sholto.Interface.Controller;
using Sholto.Interface.Controller.Mappings;
using Sholto.App;
using Sholto.App.Lifecycle;
using Sholto.App.Recording;
using Sholto.App.Settings;
using Sholto.App.SystemResources;
using Sholto.App.Audio.Dropouts;
using Sholto.Interface.MainUI;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Host;

public sealed class SholtoStartup : IApplicationStartup
{
    private Sholto.Interface.Controller.IControlSurface? _controller;
    private InputStack? _inputStack;
    private IAppLifecycle? _lifecycle;
    private DispatcherTimer? _statsTimer;
    // Resolves its initial theme through Avalonia's AssetLoader (avares://) — see
    // IThemeContext's doc — so, unlike every other leaf below, it cannot be built
    // in Program.BuildAvaloniaApp's factory lambda (runs before Initialize(), with
    // no live Avalonia application to load bundled themes through). Stays here.
    private IThemeContext? _themeContext;
    private IThemeCatalog? _themeCatalog;
    private ProcessStats? _processStats;
    private Sholto.Interface.Controller.IControllerMappings? _mappingRegistry;
    private IMidiConnection? _midiManager;

    // Which world this process runs against — real FLX4 + real window + real view
    // model, or (later) a scripted stand-in. Chosen once, at the entry point
    // (Program.BuildAvaloniaApp), and handed in here; App itself never picks. The
    // factory only ASSEMBLES the three entities Orchestrator binds — every leaf
    // collaborator below is still built by this class. See ISholtoEntities.
    private readonly ISholtoEntities _entities;
    private readonly ILiveEntitySeeds _seeds;

    // The plain-.NET leaves (tool stack, decoder, analysis stack, deck factory,
    // storage, device enumeration, track scanner) — built in Program.BuildAvaloniaApp,
    // before Avalonia's own setup runs, and handed in here. See SholtoStack for what's
    // inside, why it had to move up, and why _themeContext above did NOT move with it.
    private readonly SholtoStack _stack;

    // The configured options objects, built once by the entry point and handed in.
    private readonly SholtoOptions _options;

    // Factories for the collaborators App used to construct itself, built by the
    // composition root (Program.BuildAvaloniaApp, or the designer ctor below).
    private readonly ICoreFactory _coreFactory;
    private readonly IAppLifecycleFactory _lifecycleFactory;
    private readonly ILifecyclePromptsFactory _promptsFactory;
    private readonly IThemeStackFactory _themeStackFactory;
    private readonly IControllerStackFactory _controllerStackFactory;
    private readonly IInputStackFactory _inputStackFactory;
    private readonly IMasterCueOutput _masterCueOutput;
    private readonly IMixRecording _mixRecording;
    private readonly IResourceMonitor _resourceMonitor;
    private readonly IPipeWireXrunMonitor _xrunMonitor;
    private readonly IFrameClock _frameClock;
    private readonly IAppThread _appThread;
    private readonly ICommandSender _sender;
    private readonly ITrayFactory _trayFactory;
    private readonly ILog _log;
    private IDisposable? _tray;

    public SholtoStartup(AppStack appStack)
    {
        _entities = appStack.Entities;
        _seeds = appStack.Seeds;
        _stack = appStack.Stack;
        _options = appStack.Options;
        _coreFactory = appStack.CoreFactory;
        _lifecycleFactory = appStack.LifecycleFactory;
        _promptsFactory = appStack.PromptsFactory;
        _themeStackFactory = appStack.ThemeStackFactory;
        _controllerStackFactory = appStack.ControllerStackFactory;
        _inputStackFactory = appStack.InputStackFactory;
        _masterCueOutput = appStack.MasterCueOutput;
        _mixRecording = appStack.MixRecording;
        _resourceMonitor = appStack.ResourceMonitor;
        _xrunMonitor = appStack.XrunMonitor;
        _frameClock = appStack.FrameClock;
        _appThread = appStack.AppThread;
        _sender = appStack.Sender;
        _trayFactory = appStack.TrayFactory;
        _log = appStack.Logs.Create("");
    }

    public void Start(IClassicDesktopStyleApplicationLifetime desktop)
    {
        // Every leaf below except _themeContext was built in
        // Program.BuildAvaloniaApp, before this method (and before
        // Initialize() ever ran) — see SholtoStack for what's inside, in
        // what order, and why.
        var themeStack = _themeStackFactory.Build();
        _themeCatalog = themeStack.Catalog;
        _themeContext = themeStack.Context;

        // Leaves are done. Hand the app-side bundle to the entity factory and let
        // IT assemble the application + window pair — that pairing (the window's
        // DataContext IS the application view model) is the factory's
        // whole reason to exist.
        // The leaves go in through ILiveEntitySeeds, not ISholtoEntities: a scripted
        // world brings its own seeds.
        _seeds.UseThemeCatalog(_themeCatalog);
        // Debug setting, read once here: the deck view models take their options when they are built.
        _options.DeckView.Value.ShowGridFit = _stack.LibraryDatabase.PeekSetting(SettingsKeys.DebugShowGridFit) is "1" or "true";
        _seeds.UseViewModelStack(new ViewModelStack(
            _options.Feature, _options.DeckView, _options.DropoutDisplay, _options.GlanceView, _options.WaveformStyle, _options.FoldersPanel,
            _stack.DeckFactory, _themeContext,
            _stack.AnalysisStack.SongSegments,
            _stack.TagRecency,
            _stack.LibrarySearch,
            _coreFactory,
            new SettingSearchColumnStore(_stack.LibraryDatabase)));

        var vm = _entities.CreateApplication();
        // The database opens after the first paint (see InitializeServices), so read the saved theme now,
        // before the window exists: the first frame already wears it instead of flipping from the default.
        if (_stack.LibraryDatabase.PeekSetting(SettingsKeys.Theme) is { Length: > 0 } savedTheme)
            vm.RestoreTheme(savedTheme);
        var core = _entities.CreateCore();
        desktop.MainWindow = (Avalonia.Controls.Window)_entities.CreateKeyboard();

        // Tray icon: same image as the window icon. Classic, like the window icon
        // (neither follows later theme changes today).
        _tray = _trayFactory.Create(desktop.MainWindow, _themeCatalog.ByName("Classic"));
        desktop.Exit += (_, _) => _tray?.Dispose();

        // Resources dot: sampled off the UI thread every couple of seconds; the bus replays the last state to the view
        // model. Started here, not in InitializeServices, so it does not depend on the controller and audio set-up.
        _resourceMonitor.Start();
        // Dropout indicator: PipeWire's xruns are read from a pw-top child on its own thread, never the audio or UI thread.
        _xrunMonitor.Start();

        // Let the window paint its first frame, THEN initialize services.
        // Posting at Background priority ensures Render runs before InitializeServices.
        desktop.MainWindow.Opened += (_, _) =>
            Dispatcher.UIThread.Post(() => InitializeServices(vm, core, desktop),
                DispatcherPriority.Background);
    }

    private void ReportConnection(bool connected) =>
        _sender.Send(new ReportDeviceConnection(connected,
            new Origin(InterfaceIds.MainUI, "controller-status", "connection")));

    private void InitializeServices(MainViewModel vm, CoreStack core, IClassicDesktopStyleApplicationLifetime desktop)
    {
        var controllerStack = _controllerStackFactory.Build(_options.Controllers.Value);
        _mappingRegistry = controllerStack.MappingRegistry;

        // The startup sequence (database open after this first paint, theme restore, folders, audio
        // output) is the headless lifecycle's; this window shows its questions. The prompts listen before
        // the lifecycle starts, so the first question finds them. The controller's sound card is built
        // before audio starts: the output picker and engine both need it to tell the controller's own
        // card apart from ordinary speakers.
        var lifecycle = _lifecycleFactory.Create(core, controllerStack.SoundCard);
        _lifecycle = lifecycle;
        _promptsFactory.Create(vm).Start();
        lifecycle.Start();

        _midiManager = controllerStack.Midi;
        // Leaves again: the MIDI stack is App's to build (mappings + manager above),
        // the control surface made out of it is the factory's to assemble.
        _seeds.UseMidi(_midiManager);
        _controller = _entities.CreateControlSurface();
        if (!_controller.Connect())
            _log.Warn("No supported controller found — use UI controls.");

        // The two entities the input stack binds: the control surface (just created) and the headless
        // core. The keyboard is not one of them: it raises raw key events, which the keyboard interface
        // turns into commands.
        var keyboard = _entities.CreateKeyboard();
        var inputStack = _inputStackFactory.Build(_controller, core, keyboard,
            _options, _frameClock, _appThread, _masterCueOutput, lifecycle);
        _inputStack = inputStack;
        // The magnet's link state reaches the view model as an event the App publishes
        // (MagnetLinkChanged), so nothing is wired here.

        // Surface controller connection state in the top-bar indicator: report it to the App (which
        // publishes it for any interface to show). Seed with the result of the first attempt above, then
        // follow the supervisor's events, which may fire off the app thread.
        ReportConnection(_controller.IsConnected);
        _controller.ConnectionChanged += connected => _appThread.Post(() => ReportConnection(connected));
        // A controller that comes back comes up dark: resubscribe so the bus replays the
        // current deck state to the adapter. (May fire off the app thread, so hop on.)
        _controller.ConnectionChanged += connected =>
        {
            if (connected) _appThread.Post(inputStack.Feedback.Resubscribe);
        };
        // The LEDs (play, pads, echo, cue, master cue, pad mode) follow state events the App
        // publishes; the controller adapter maps them.
        inputStack.Performance.Tick.Start();
        inputStack.Performance.PhaseMeter.Start();
        inputStack.Performance.VocalClash.Start();

        // SHOLTO_DEBUG_STATS=1 → top-right CPU/RAM readout, sampled once per second.
        _processStats = _stack.ProcessStats;
        if (_processStats.Enabled)
        {
            // Warm-up read so the first displayed value isn't garbage from the
            // long since-startup interval.
            _ = _processStats.Sample();
            _statsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _statsTimer.Tick += (_, _) => vm.DebugStats = _processStats.SampleString();
            _statsTimer.Start();
        }

        desktop.Exit += (_, _) =>
        {
            _resourceMonitor.Dispose();
            _xrunMonitor.Dispose();
            _inputStack?.Dispose();
            _statsTimer?.Stop();
            // Quitting mid-recording finalises the WAV before the audio engine goes.
            if (_mixRecording.IsRecording) _mixRecording.Stop();
            _lifecycle?.Stop();
            _controller?.Dispose();
        };
    }
}
