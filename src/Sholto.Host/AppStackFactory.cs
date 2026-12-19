using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.BeatTracking;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.ToolBoundary;
using Sholto.Data;
using Sholto.App.Audio;
using Sholto.App.Audio.Dropouts;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.App.ExternalTools;
using Sholto.App.Storage;
using Sholto.App.Storage.Backup;
using Sholto.Interface.Controller;
using Sholto.Interface.Keyboard;
using Sholto.App;
using Sholto.App.Lifecycle;
using Sholto.App.Lifecycle.Folders;
using Sholto.App.Performance;
using Sholto.App.Recording;
using Sholto.App.SystemResources;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Views;

using Sholto.Interface.MainUI;
using Sholto.Interface.Controller.Gestures;

namespace Sholto.Host;

public sealed class AppStackFactory : IAppStackFactory
{
    public AppStack Create()
    {
        // One KeyFactory, shared by the analysis stack and the storage's
        // database factory (which builds the key serializer).
        var keyFactory = new KeyFactory();
        // The app's one console log factory: every logging assembly's entry type below gets it.
        var logs = new ConsoleLogFactory(Console.Out);
        var options = new SholtoOptions(logs);
        // The app thread (the UI thread), shared by the decks, the entities and the input stack.
        var appThread = new AvaloniaAppThread();
        var toolOutcomes = new ToolOutcomeFactory();
        // One tempo fitter:: the BPM (DetectedBeatsFactory) and the grid anchor (BeatgridAnalyzer) come from the same fit.
        var beatTempoFitter = new BeatTempoFitter(options.BeatFit);
        var detectedBeats = new DetectedBeatsFactory(beatTempoFitter);
        // The analysis folder, late-bound: it has no root until LibraryFolders settles it at startup, and stems fail
        // closed until then.
        var analysisFolder = new AnalysisFolder();
        // Priority ranking: the audio thread real-time, analysis at idle priority and paused while a deck plays.
        var linux = OperatingSystem.IsLinux();
        IThreadScheduling threadScheduling = linux ? new LinuxThreadScheduling() : new NullThreadScheduling();
        var backgroundWork = new BackgroundWork(options.BackgroundWork, threadScheduling);
        var playbackActivity = new PlaybackActivity();
        var batchContext = new BatchRunContext();
        IBackgroundCommandFactory backgroundCommands = new BackgroundCommandFactory(
            options.BackgroundWork, linux ? new LinuxBackgroundToolProbe(Environment.GetEnvironmentVariable) : new NoBackgroundToolProbe());
        var batchPauser = new BatchProcessPauser(playbackActivity, batchContext,
            linux ? new LinuxProcessTreeSignaller() : new NullProcessTreeSignaller(), options.BackgroundWork, logs.Create("Batch"));
        var audioPromoter = new AudioThreadPromoter(threadScheduling,
            linux ? new RtkitRealtimeKit() : new NullRealtimeKit(), options.AudioPriority, logs.Create("AudioPriority"));
        // Beat detection runs in process: the Beat This! network (MIT weights) in src/Sholto.App.BeatTracking.
        var beatTracking = new BeatAnalyzerFactory(new HttpClient { Timeout = Timeout.InfiniteTimeSpan })
            .Create(options.BeatTracker, detectedBeats, batchContext, backgroundWork);
        var stackFactory = new SholtoStackFactory(
            new ExternalToolStackFactory(
                new ExternalToolFinderFactory(),
                beatTracking.Locator,
                toolOutcomes,
                options.StemSeparation,
                options.BeatTracker,
                analysisFolder,
                logs,
                backgroundCommands,
                batchPauser),
            new AnalysisStackFactory(keyFactory, beatTempoFitter, options.GridHealth, options.WaveformBands, options.WaveformDetail, options.KeyAnalysis, backgroundWork, logs),
            beatTracking.Analyzer,
            new SholtoStorage(new DatabaseStackFactory(keyFactory, logs), new SholtoDbContextOptionsFactory(), new LibraryBackup(), logs),
            appThread,
            options.Loop,
            backgroundWork,
            batchContext,
            backgroundCommands,
            logs);
        var stack = stackFactory.Build();
        // The one bus: the App side publishes onto it, the interfaces subscribe to it.
        var bus = new DataBus(new ConsoleHandlerFailureSink(logs));
        // The hint count is asked while the window is being built (the faceplate dock's hint policy), before the
        // input stack registers the other handlers, so it is answered from here.
        var hintCounter = new HintCounter(stack.LibraryDatabase, logs);
        bus.Register<GetHintShownCount, Task<int>>(hintCounter);
        // The tour's progress is asked as soon as its view model is built with the window, so it is answered from here too.
        var tutorialProgress = new TutorialProgressStore(stack.LibraryDatabase, new TutorialProgressCodec(), logs);
        bus.Register<SaveTutorialProgress>(tutorialProgress);
        bus.Register<GetTutorialProgress, Task<TutorialProgress>>(tutorialProgress);
        // Its frame clock, shared by the entities and the input stack.
        var frameClock = new DispatcherFrameClock();
        // MASTER CUE reaches the audio engine through this once the engine exists.
        var masterCueOutput = new MasterCueOutput();
        // The mix recording's master tap: one for the app's life, so every router the engine builds (one per
        // output-device switch) feeds the same recording.
        var mixRecorder = new MixRecorder();
        var mixRecording = new MixRecording(mixRecorder, new StereoSampleRingFactory(options.MixRecording),
            new MixRecordingPaths(options.MixRecording), new WavSinkFactory(), new MixRecordingWriterFactory(options.MixRecording),
            bus, frameClock, logs, options.MixRecording);
        // CPU and memory headroom for the top bar's resources dot. Only Linux can be read today; elsewhere the
        // null sampler never reports and the dot stays hidden.
        IResourceSampler resourceSampler = OperatingSystem.IsLinux()
            ? new ProcResourceSampler("/proc/stat", "/proc/meminfo")
            : new NullResourceSampler();
        var cpuMonitor = new ResourceMonitor(resourceSampler, new ResourceLevelClassifier(options.Resources), bus, appThread,
            TimeProvider.System, options.Resources);
        // The NVIDIA GPU's load for the system report (not the top bar), through NVML; no driver, no row.
        IGpuSource gpuSource = OperatingSystem.IsLinux() || OperatingSystem.IsWindows()
            ? new NvmlGpuSource(new NvmlLibrary(OperatingSystem.IsWindows() ? "nvml.dll" : "libnvidia-ml.so.1"))
            : new NullGpuSource();
        var gpuMonitor = new GpuMonitor(gpuSource, stack.ToolStack.StemDevice, bus, appThread, TimeProvider.System, options.Resources);
        IResourceMonitor resourceMonitor = new CompositeResourceMonitor([cpuMonitor, gpuMonitor]);
        // Audio dropouts: Sholto's late callbacks and PipeWire's xruns (Linux), merged into one AudioDropout event for the top bar.
        var dropoutReporter = new DropoutReporter(appThread, bus, TimeProvider.System, options.Dropouts, logs.Create("Dropout"));
        IPipeWireXrunMonitor xrunMonitor = OperatingSystem.IsLinux()
            ? new PipeWireXrunMonitor(new PwTopProcessFeed(options.Dropouts, logs.Create("Dropout")), new PwTopRowFactory(),
                new PwDumpOwnStreamLocator(new OwnStreamFactory(), Environment.ProcessId), dropoutReporter, TimeProvider.System,
                options.Dropouts, logs.Create("Dropout"))
            : new NoPipeWireXrunMonitor();
        // The audio callback timing: logged once a minute, watched for late callbacks, and readable on demand (the system report asks).
        var timingReporter = new AudioTimingSourceReporter(new DropoutWatchingTimingReporter(
            new AudioTimingReporter(options.AudioTiming, logs.Create("AudioTiming")), dropoutReporter, options.Dropouts));
        bus.Register<GetAudioTiming, AudioTimingReading>(new AudioTimingQueryHandler(timingReporter));
        var coreFactory = new CoreFactory(
            stack.TrackScanner, stack.AnalysisStack.KeyStore, stack.ToolStack.StemCache, stack.AnalysisStack.Reporter,
            stack.AnalysisStack.KeyAnalyzer, stack.Decoder, stack.Crossfade, appThread, bus, frameClock,
            new GatedStemSeparator(stack.ToolStack.Stems, stack.StemGate, stack.AnalysisStack.Reporter), options.Load, options.HotCue, logs,
            new BatchScheduling(backgroundWork, playbackActivity, batchContext, options.BackgroundWork), playbackActivity);
        var lifecycleFactory = new AppLifecycleFactory(
            stack.LibraryDatabase, stack.ThemePreference, stack.MusicDirPreference, stack.AnalysisDirPreference,
            analysisFolder, stack.StemGate, new StemFolderMover(new DirectoryRename(), options.AnalysisFolder, logs.Create("StemMove")),
            new FolderCheck(options.AnalysisFolder), stack.OutputDevicePreference,
            stack.WaveformStylePreference, stack.BackspinTimePreference, stack.BackspinDistancePreference, stack.LegacyShortlistPreference,
            stack.TrackListPreference, new SavedTrackListCodec(),
            stack.OutputEnumerator, new AudioEngineFactory(new CueOutputRouterFactory(options.AudioTiming, audioPromoter), logs, mixRecorder,
                options.AudioOutput, timingReporter,
                new ChannelLayoutCheck(OperatingSystem.IsWindows() ? new WasapiEndpointFormatProbe(new ChannelMaskReader()) : new NoEndpointFormatProbe())),
                [stack.FlacStrategy],
            stack.PipeWireRouter, stack.DeckFormat, masterCueOutput, stack.ToolStack.Check, appThread, bus,
            // The two environment overrides and the legacy default stem root, read here and nowhere else.
            Environment.GetEnvironmentVariable("SHOLTO_MUSIC_DIR"),
            Environment.GetEnvironmentVariable(ExternalToolOptionsFactory.CacheRootVariable),
            new ExternalToolOptionsFactory(new ExternalToolCatalog()).ForCurrentPlatform().CacheRoot,
            logs);
        var iconFactory = new AppIconFactory();
        var entities = new LiveEntities(bus, bus, bus, bus, frameClock, appThread, iconFactory, options.Tutorial, options.Guide, logs);
        return new AppStack(entities, entities, stack, options,
            coreFactory, lifecycleFactory, new LifecyclePromptsFactory(bus, bus, appThread, logs),
            new ThemeStackFactory(logs), new ControllerStackFactory(logs, new MidiPortOpenerFactory(options.WinMmMidi, TimeProvider.System, logs)),
            new InputStackFactory(bus, bus, bus, bus, bus, new CommandHandlersFactory(appThread, bus, hintCounter, options.Glance, logs, options.BeatJump, mixRecording), new PerformanceFactory(logs, bus),
                new ControllerInputFactory(), new KeyboardInputFactory()),
            masterCueOutput, mixRecording, resourceMonitor, xrunMonitor, frameClock, appThread, bus, new TrayFactory(iconFactory, logs), logs);
    }
}
