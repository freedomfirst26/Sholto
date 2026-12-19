using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using Sholto.App.Lifecycle;
using Sholto.Data;
using Sholto.Interface.Faceplate;
using Sholto.Interface.Faceplate.Devices.DdjFlx4;
using Sholto.Interface.Faceplate.Model;
using Sholto.Interface.Faceplate.Views;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The real main window, shown headless, over a <see cref="TestMainViewModelFactory"/> main view model that
/// holds a real tour: the bundled script, a memory progress store, a reduced-motion preference and a hand-driven
/// clock. The tour talks to its own bus (the store is registered there before the tour reads its progress, which
/// happens while the main view model is built). Keys are pressed on the window, and the modal key router records
/// which modal each routed key went to.</summary>
internal sealed class TourWindowRig
{
    public TourWindowRig()
    {
        AvaloniaTestApp.EnsureStarted();
        var store = new MemoryTutorialProgressStore();
        TourBus.Register<SaveTutorialProgress>(store);
        TourBus.Register<GetTutorialProgress, Task<TutorialProgress>>(store);
        var tours = new TutorialViewModelFactory(new TutorialScriptLoader(new TutorialScriptFactory()), TourBus, TourBus,
            TourBus, new ImmediateAppThread(), new ManualFrameClock(), new FixedMotionPreference(true),
            Options.Create(new TutorialOptions()), Options.Create(new GuideOptions()), new TourMenuViewModelFactory());
        var app = new TestMainViewModelFactory(tours).Create(new AudioFileDecoder([]));
        Vm = app.Vm;
        var themes = new ThemeStackFactory(new RecordingLogFactory()).Build();
        var overlay = new FaceplateOverlayFactory(new FaceplateDocLoader(), app.Bus, app.Bus).Create(new DdjFlx4Faceplate());
        Window = new MainWindow(overlay, themes.Catalog, Router, new AppIconFactory(), new ThemeBrushesFactory(),
            new RecordingLogFactory()) { DataContext = Vm };
        Window.Show();
        Settle();
    }

    public DataBus TourBus { get; } = new(new ThrowingFailureSink());

    public RecordingModalKeyRouter Router { get; } = new();

    public MainViewModel Vm { get; }

    public ITutorialViewModel Tour => Vm.Tutorial!;

    public MainWindow Window { get; }

    public Grid RootGrid => (Grid)Window.Content!;

    public GuideLayer Layer => RootGrid.FindControl<Panel>("GuideHost")!.Children.OfType<GuideLayer>().Single();

    public GuideSpotlight Spotlight => Layer.FindControl<GuideSpotlight>("Spotlight")!;

    public void Press(Key key)
    {
        Window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        Settle();
    }

    /// <summary>Runs layout and the dispatcher until the window is still.</summary>
    public void Settle()
    {
        for (var i = 0; i < 4; i++)
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
        Dispatcher.UIThread.RunJobs();
    }

    public void Close() => Window.Close();

    /// <summary>The real router, recording the modal each key was routed to.</summary>
    public sealed class RecordingModalKeyRouter : IModalKeyRouter
    {
        private readonly ModalKeyRouter _inner = new();

        public List<(IModal Modal, Key Key)> Routed { get; } = [];

        public bool Route(IModal modal, Key key, KeyModifiers modifiers)
        {
            Routed.Add((modal, key));
            return _inner.Route(modal, key, modifiers);
        }
    }
}
