using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.TestSupport;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>A <see cref="TutorialViewModel"/> over a small inline script, a fake stage and Faceplate, a recording
/// sender, an asker that answers a chosen progress, a real bus for events, and a hand-driven clock.
/// <para>Script: <c>a</c> (essential: <c>a.1</c>, <c>a.2</c> read); <c>b</c> (essential: <c>load.pick</c> deckLoaded 0,
/// then <c>b.read</c>); <c>c</c> (optional, needs Deck 1 loaded: <c>c.1</c>); <c>d</c> (essential: <c>d.play</c>,
/// controlPressed <c>deck.play</c> on deck 0).</para></summary>
internal sealed class TutorialRig
{
    public static readonly DateTime Start = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

    public TutorialRig(TutorialProgress? saved = null, bool offer = true, bool reducedMotion = false, int pulseMs = 1100)
    {
        Asker = new FakeAsker(saved ?? new TutorialProgress(TutorialStatus.NotStarted, null, []));
        Tour = new TutorialViewModel(NewScript(), Stage, Sender, Asker, Bus, new ImmediateAppThread(), Clock,
            new FixedMotionPreference(reducedMotion),
            Options.Create(new TutorialOptions { OfferOnFirstRun = offer }),
            Options.Create(new GuideOptions { PulsePeriodMs = pulseMs }),
            Menus);
    }

    public DataBus Bus { get; } = new(new ThrowingFailureSink());

    public FakeStage Stage { get; } = new();

    public RecordingSender Sender { get; } = new();

    public FakeAsker Asker { get; }

    public ManualFrameClock Clock { get; } = new(Start);

    public RecordingMenuFactory Menus { get; } = new();

    public FakeMenu Menu => Menus.Menu!;

    public TutorialViewModel Tour { get; }

    public TutorialProgress LastSaved => Sender.Saved[^1].Progress;

    public void Settle() => Bus.Publish(new StartupSettled());

    public void Load(int deck, string path) =>
        Bus.Publish(new DeckContentChanged(deck, new DeckTrack(path, "Song", "Artist", TimeSpan.FromMinutes(3)),
            DeckLoadState.Loaded, true, null));

    /// <summary>Moves the clock on and runs one frame.</summary>
    public void Wait(int ms)
    {
        Clock.Advance(TimeSpan.FromMilliseconds(ms));
        Clock.Tick();
    }

    private static TutorialScript NewScript() => new(
    [
        Chapter("a", true, TutorialNeed.None, Read("a.1", "a"), Read("a.2", "a")),
        Chapter("b", true, TutorialNeed.None,
            Step("load.pick", "b", TutorialAdvance.DeckLoaded, 0, null), Read("b.read", "b")),
        Chapter("c", false, TutorialNeed.DeckLoaded, Read("c.1", "c")),
        Chapter("d", true, TutorialNeed.None, Step("d.play", "d", TutorialAdvance.ControlPressed, 0, "deck.play")),
    ]);

    private static TutorialChapter Chapter(string id, bool essential, TutorialNeed need, params TutorialStep[] steps) =>
        new(id, id.ToUpperInvariant(), "TourScreenGlyph", essential, need, steps);

    private static TutorialStep Read(string id, string chapter) =>
        Step(id, chapter, TutorialAdvance.Next, -1, null);

    private static TutorialStep Step(string id, string chapter, TutorialAdvance advance, int advanceDeck, string? control) =>
        new(id, chapter, "library.list", control is null ? -1 : 0, CalloutSide.Auto, id, id, [], advance, advanceDeck,
            control);

    public sealed class FakeStage : ITutorialStage
    {
        private bool _searchOpen;
        private bool _searchQuery;
        private bool _faceplateOpen;
        private ITutorialFaceplate? _faceplate;
        private readonly bool[] _tuners = new bool[2];

        public bool IsSearchOpen { get => _searchOpen; set { _searchOpen = value; Changed?.Invoke(); } }

        public bool HasSearchQuery { get => _searchQuery; set { _searchQuery = value; Changed?.Invoke(); } }

        public bool IsFaceplateOpen { get => _faceplateOpen; set { _faceplateOpen = value; Changed?.Invoke(); } }

        public ITutorialFaceplate? Faceplate { get => _faceplate; set { _faceplate = value; Changed?.Invoke(); } }

        public bool IsTunerOpen(int deck) => _tuners[deck];

        public void SetTuner(int deck, bool open)
        {
            _tuners[deck] = open;
            Changed?.Invoke();
        }

        public event Action? Changed;
    }

    public sealed class FakeFaceplate : ITutorialFaceplate
    {
        public List<(string Id, int Deck)> Shown { get; } = [];

        public void Show(string controlId, int deck) => Shown.Add((controlId, deck));

        public void Press(string controlId, int deck) => Pressed?.Invoke(controlId, deck);

        public event Action<string, int>? Pressed;
    }

    public sealed class RecordingSender : ICommandSender
    {
        public List<SaveTutorialProgress> Saved { get; } = [];

        public void Send<T>(in T command) where T : struct, ICommand
        {
            if (command is SaveTutorialProgress save)
                Saved.Add(save);
        }
    }

    public sealed class FakeAsker(TutorialProgress answer) : IQueryAsker
    {
        private readonly TutorialProgress _answer = answer;

        public TR Ask<TQ, TR>(in TQ query) where TQ : struct, IQuery<TR> =>
            query is GetTutorialProgress ? (TR)(object)Task.FromResult(_answer) : default!;
    }

    public sealed class RecordingMenuFactory : ITourMenuViewModelFactory
    {
        public FakeMenu? Menu { get; private set; }

        public ITourMenuViewModel Create(ITutorialRunner runner) => Menu = new FakeMenu();
    }

    public sealed class FakeMenu : ITourMenuViewModel
    {
        public List<TourMenuMood> Opened { get; } = [];

        public TourMenuMood Mood => Opened.Count == 0 ? TourMenuMood.Menu : Opened[^1];

        public IReadOnlyList<TourChapterRow> Chapters => [];

        public int HighlightedIndex => -1;

        public void Open(TourMenuMood mood) => Opened.Add(mood);

        public void Play(int index) { }

        public bool IsOpen => Opened.Count > 0;

        public ModalScrimClick ScrimClick => ModalScrimClick.Dismisses;

        public bool CapturesText => false;

        public string Eyebrow => "TOUR";

        public ModalTone Tone => ModalTone.Accent;

        public string Title => "The tour";

        public string? Subtitle => null;

        public string KeyHint => "";

        public ModalWidth Width => ModalWidth.Regular;

        public ModalButtons Buttons => new("Close", null, null);

        public bool CanGoBack => false;

        public bool CanConfirm => false;

        public void Dismiss() { }

        public bool HandleKey(Avalonia.Input.Key key, Avalonia.Input.KeyModifiers modifiers) => false;

        public void Back() { }

        public void Confirm() { }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged
        {
            add { }
            remove { }
        }
    }
}
