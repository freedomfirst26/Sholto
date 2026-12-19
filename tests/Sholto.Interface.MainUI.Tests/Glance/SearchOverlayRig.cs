using Microsoft.Extensions.Options;
using Avalonia.Controls;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Audio;
using Sholto.App.Library;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Controls.Knob;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Models;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Glance;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Glance;

/// <summary>The Glance overlay shown in a headless window over a real <see cref="MainViewModel"/> whose Glance is the
/// <see cref="GlanceRig"/>'s, so a click on the overlay can be read off the commands the rig logs.</summary>
internal sealed class SearchOverlayRig
{
    public GlanceRig Rig { get; }
    public MainViewModel Vm { get; }
    public SearchOverlay Overlay { get; } = new();

    public SearchOverlayRig(bool keyboardShortcuts = false)
    {
        Rig = new GlanceRig(keyboardShortcuts: keyboardShortcuts);
        var bus = Rig.Bus;
        var themes = new ThemeStackFactory(new RecordingLogFactory()).Build();
        var appThread = new ImmediateAppThread();
        var deck1 = new DeckViewModelFactory(bus, bus, themes.Context, Options.Create(new FeatureOptions { ShowSectionMap = false }),
            Options.Create(new DeckViewOptions()), Options.Create(new WaveformStyleOptions()), new NoPeaksFactory(), new DiscBloomFactory(new ManualFrameClock()), new ManualFrameClock()).Create(0);
        var deck2 = new DeckViewModelFactory(bus, bus, themes.Context, Options.Create(new FeatureOptions { ShowSectionMap = false }),
            Options.Create(new DeckViewOptions()), Options.Create(new WaveformStyleOptions()), new NoPeaksFactory(), new DiscBloomFactory(new ManualFrameClock()), new ManualFrameClock()).Create(1);
        var waveformStyle = new WaveformStyleViewModel(new WaveformStylesFactory(Options.Create(new WaveformStyleOptions())).Create(), bus);
        var themeViewModel = new ThemeViewModel(themes.Context, themes.Catalog, bus, new RecordingLogFactory());
        var overlays = new OverlayViewModelFactory(new TagRecency(), bus, bus, bus, appThread);
        Vm = new MainViewModelFactory(
            themeViewModel,
            overlays,
            Rig.Library,
            bus,
            bus,
            appThread,
            Rig.Glance,
            new LoadFeedbackViewModel(bus, bus),
            new TrackActionsViewModel(overlays.NewName()),
            new OutputPickerViewModel(),
            deck1,
            deck2,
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
            new TrackListViewModel(bus, bus)).Create();
        // The overlay draws from the theme's brushes, which the real window publishes to its resources.
        var window = new Window { Width = 1100, Height = 760 };
        window.Resources.MergedDictionaries.Add(new ThemeBrushesFactory().Create(themes.Catalog.All[0]));
        window.Content = Overlay;
        Overlay.DataContext = Vm;
        window.Show();
    }
}
