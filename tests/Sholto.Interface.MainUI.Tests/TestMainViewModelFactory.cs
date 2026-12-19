using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Controls.Knob;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.Data;
using Sholto.App;
using Sholto.App.Decks;
using Sholto.Interface.MainUI.Models;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Glance;
using Sholto.App.Audio;
using Sholto.App.Dsp;
using Sholto.App.Library;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>Builds a real <see cref="MainViewModel"/> over a real headless core the way Bench's
/// BenchAppFactory does: real pure-compute collaborators, no database, no audio device, no stems on
/// disk, and decks from <see cref="TestDeckFactory"/>. Callers run
/// <see cref="AvaloniaTestApp.EnsureStarted"/> first (themes load through the
/// AssetLoader). The app thread is immediate and the bus throws on a failed handler. A tour factory, when given,
/// is passed through to the main view model's factory.</summary>
internal sealed class TestMainViewModelFactory(ITutorialViewModelFactory? tutorial = null)
{
    private readonly ITutorialViewModelFactory? _tutorial = tutorial;

    public TestApp Create(IAudioFileDecoder decoder)
    {
        var themes = new ThemeStackFactory(new RecordingLogFactory()).Build();
        // A filesystem query against a directory that never exists always answers
        // "not present".
        var stemPresence = new StemFilePresence(_ => Path.Combine(Path.GetTempPath(), "sholto-tests-no-stems"));
        var tagRecency = new TagRecency();
        var bus = new DataBus(new ThrowingFailureSink());
        var appThread = new ImmediateAppThread();
        var clock = new SettableFrameClock();
        var sessions = new DeckSessionFactory(
            new TestDeckFactory(), new PhraseSectionAnalyzer(new BarFeatureExtractor(new PhraseSectionOptions()), new PhraseSectionLabeler(new PhraseSectionOptions()), new PhraseSectionOptions()), clock, appThread, bus, new RecordingLogFactory());
        var deck1 = sessions.Create(0);
        var deck2 = sessions.Create(1);
        var core = new CoreFactory(
            new TrackScanner(new FileRatingScale()), new NullKeyAnalysisStore(), stemPresence,
            new AnalysisReporter(new[] { AnalysisSteps.Beats }), new KeyAnalyzer(Options.Create(new KeyAnalysisOptions())), decoder,
            new EqualPowerCrossfade(), appThread, bus, clock, new Sholto.TestSupport.UnavailableStemSeparator(),
            Microsoft.Extensions.Options.Options.Create(new LoadOptions()),
            Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.HotCueOptions()), new RecordingLogFactory()).Build(deck1, deck2);
        var rows = new LibraryRowsViewModel(bus, new TrackRowFactory(themes.Context));
        var deckViewModels = new DeckViewModelFactory(
            bus, bus, themes.Context, Options.Create(new FeatureOptions()), Options.Create(new DeckViewOptions()), Options.Create(new WaveformStyleOptions()), new NoPeaksFactory(),
            new DiscBloomFactory(new ManualFrameClock()), new ManualFrameClock());
        var deck1ViewModel = deckViewModels.Create(0);
        var deck2ViewModel = deckViewModels.Create(1);
        var clocks = new DeckViewModelClockSource(deck1ViewModel, deck2ViewModel);
        var glance = new GlanceViewModelFactory(
            bus, bus, bus, appThread, clock, rows, tagRecency,
            new GlanceHeaderViewModel(clocks, clock, bus, new DeckSlotFactory(clocks, new FixedMotionPreference(false), Options.Create(new GlanceViewOptions()))),
            new FixedMotionPreference(false), Options.Create(new GlanceViewOptions()), new RecordingLogFactory()).Create();
        var waveformStyle = new WaveformStyleViewModel(new WaveformStylesFactory(Options.Create(new WaveformStyleOptions())).Create(), bus);
        var themeViewModel = new ThemeViewModel(themes.Context, themes.Catalog, bus, new RecordingLogFactory());
        var vm = new MainViewModelFactory(
            themeViewModel,
            new OverlayViewModelFactory(tagRecency, bus, bus, bus, appThread),
            rows,
            bus,
            bus,
            appThread,
            glance,
            new LoadFeedbackViewModel(bus, bus),
            new TrackActionsViewModel(new OverlayViewModelFactory(tagRecency, bus, bus, bus, appThread).NewName()),
            new OutputPickerViewModel(),
            deck1ViewModel,
            deck2ViewModel,
            waveformStyle,
            new LayoutWizardViewModel(waveformStyle, new WaveformStyleOptionFactory(), new WaveformPreviewRenderer(),
                new DemoWaveformFactory(), new WaveformPreviewScroll(new ManualFrameClock()), appThread,
                themeViewModel, new ThemeOptionFactory(), new RecordingLogFactory()),
            new SettingsViewModel(bus, bus, new KnobScaleFactory()),
            new FoldersViewModel(bus, bus, bus, new FolderRowViewModelFactory(),
                Microsoft.Extensions.Options.Options.Create(new FoldersPanelOptions()), new RecordingLogFactory()),
            new SystemReportViewModel(bus, bus),
            new CollapseToIconSequence(new FakeFrameClock(), new FixedMotionPreference(false),
                new CollapseToIconOptions("faceplate", new CollapseToIconTimingsFactory().Standard()),
                new AlwaysHintPolicy()),
            new TrackListViewModel(bus, bus), tutorial: _tutorial).Create();
        return new TestApp(vm, core, bus);
    }
}
