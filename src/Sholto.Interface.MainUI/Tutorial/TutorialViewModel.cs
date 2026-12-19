using System.ComponentModel;
using Avalonia.Input;
using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Runs the tour: which step is on screen, what moves it on, and what is saved. It reads the saved
/// progress once, offers the welcome when the startup questions are over, and listens for the DJ's move on a try
/// step (bus events and <see cref="ITutorialStage"/> changes). Steps are found by index into one flat list built
/// from the script once.</summary>
public sealed class TutorialViewModel : ITutorialViewModel, IFrameTickHandler, IEventHandler<StartupSettled>,
    IEventHandler<DeckContentChanged>, IEventHandler<DeckPlayStateChanged>, IEventHandler<MarkerAdded>
{
    /// <summary>Interfaces observe the frame after the App core (0..99).</summary>
    private const int FrameOrder = 150;

    private const int NoStep = -1;
    private const int AnyDeck = -1;
    private const int Deck1 = 0;
    private const string LoadPickStepId = "load.pick";

    private readonly TutorialScript _script;
    private readonly ITutorialStage _stage;
    private readonly ICommandSender _sender;
    private readonly IAppThread _appThread;
    private readonly IFrameClock _clock;
    private readonly IMotionPreference _motion;
    private readonly bool _offerOnFirstRun;
    private readonly TimeSpan _tryStepAdvanceDelay;

    private readonly List<TutorialStep> _steps = [];
    private readonly List<int> _chapterOfStep = [];
    private readonly List<int> _chapterFirstStep = [];
    private readonly Dictionary<string, int> _stepIndex = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _chapterIndex = new(StringComparer.Ordinal);
    private readonly string?[] _deckPaths = new string?[2];
    private readonly string?[] _stepStartPaths = new string?[2];
    private readonly bool[] _deckLoaded = new bool[2];

    private TutorialProgress _progress = new(TutorialStatus.NotStarted, null, []);
    private readonly List<string> _done = [];
    private bool _progressKnown;
    private bool _progressSavedHere;
    private bool _settled;
    private bool _offered;

    private int _index = NoStep;
    private bool _isShowing;
    private bool _isSucceeded;
    private DateTime? _advanceAt;
    private bool _essentialRun;
    private bool _skipDone;
    private int _detourReturn = NoStep;
    private ITutorialFaceplate? _faceplate;

    public TutorialViewModel(TutorialScript script, ITutorialStage stage, ICommandSender sender, IQueryAsker asker,
        IEventSubscriber subscriber, IAppThread appThread, IFrameClock clock, IMotionPreference motion,
        IOptions<TutorialOptions> tutorial, IOptions<GuideOptions> guide, ITourMenuViewModelFactory menus)
    {
        _script = script;
        _stage = stage;
        _sender = sender;
        _appThread = appThread;
        _clock = clock;
        _motion = motion;
        _offerOnFirstRun = tutorial.Value.OfferOnFirstRun;
        _tryStepAdvanceDelay = TimeSpan.FromMilliseconds(tutorial.Value.TryStepAdvanceDelayMs);
        PulsePeriod = TimeSpan.FromMilliseconds(guide.Value.PulsePeriodMs);
        Flatten();

        Menu = menus.Create(this);

        _stage.Changed += OnStageChanged;
        AttachFaceplate();
        _clock.Subscribe(this, FrameOrder);
        subscriber.Subscribe<DeckContentChanged>(this);
        subscriber.Subscribe<DeckPlayStateChanged>(this);
        subscriber.Subscribe<MarkerAdded>(this);
        subscriber.Subscribe<StartupSettled>(this);

        asker.AskAsync<GetTutorialProgress, TutorialProgress>(new GetTutorialProgress())
            .ContinueWith(OnProgressRead, TaskContinuationOptions.ExecuteSynchronously);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public TutorialScript Script => _script;

    public TutorialProgress Progress => _progress;

    public ITourMenuViewModel Menu { get; }

    public bool IsShowing => _isShowing;

    public TutorialStep? CurrentStep => _index == NoStep ? null : _steps[_index];

    public TutorialChapter? CurrentChapter => _index == NoStep ? null : _script.Chapters[_chapterOfStep[_index]];

    public int StepNumber => _index == NoStep ? 0 : _index - _chapterFirstStep[_chapterOfStep[_index]] + 1;

    public int StepCount => CurrentChapter?.Steps.Count ?? 0;

    public bool IsSucceeded => _isSucceeded;

    public GuideStepMode Mode =>
        _stage.IsFaceplateOpen ? GuideStepMode.Bare
        : CurrentStep is { IsTry: true } ? GuideStepMode.Try
        : GuideStepMode.Read;

    public bool IsMotionReduced => _motion.Reduced;

    public TimeSpan PulsePeriod { get; }

    public void StartEssentials()
    {
        var essentials = EssentialChapters();
        if (essentials.Count == 0)
            return;

        _essentialRun = true;
        _skipDone = essentials.Any(c => !IsDone(c));

        if (_progress.Status == TutorialStatus.InProgress
            && _progress.StepId is { } saved
            && _stepIndex.TryGetValue(saved, out var savedIndex)
            && _script.Chapters[_chapterOfStep[savedIndex]] is { IsEssential: true } savedChapter
            && !IsDone(savedChapter))
        {
            EnterAt(savedIndex);
            return;
        }

        var first = essentials.FirstOrDefault(c => !IsDone(c)) ?? essentials[0];
        EnterAt(_chapterFirstStep[_chapterIndex[first.Id]]);
    }

    public void StartChapter(string chapterId)
    {
        if (!_chapterIndex.TryGetValue(chapterId, out var chapter))
            return;

        _essentialRun = false;
        _skipDone = false;
        EnterAt(_chapterFirstStep[chapter]);
    }

    public void Decline()
    {
        Hide();
        Save(TutorialStatus.Declined, CurrentStep?.Id);
    }

    public void Next()
    {
        if (!_isShowing || _index == NoStep)
            return;

        if (_detourReturn != NoStep)
        {
            var back = _detourReturn;
            _detourReturn = NoStep;
            ShowStep(back);
            return;
        }

        var chapter = _chapterOfStep[_index];
        var lastOfChapter = _index == _chapterFirstStep[chapter] + _script.Chapters[chapter].Steps.Count - 1;
        if (!lastOfChapter)
        {
            ShowStep(_index + 1);
            return;
        }

        EndChapter(chapter);
    }

    public void Back()
    {
        if (!_isShowing || _index == NoStep || _detourReturn != NoStep)
            return;
        if (_index > _chapterFirstStep[_chapterOfStep[_index]])
            ShowStep(_index - 1);
    }

    public void Pause()
    {
        if (!_isShowing)
            return;
        Hide();
        Save(RunningStatus(), CurrentStep?.Id);
    }

    public void OpenMenu() =>
        Menu.Open(_progress.Status == TutorialStatus.Finished ? TourMenuMood.Finished : TourMenuMood.Menu);

    public void TargetMissing() => Next();

    public bool HandleKey(Key key, KeyModifiers modifiers)
    {
        if (key == Key.F1)
        {
            if (_isShowing)
                Pause();
            else
                OpenMenu();
            return true;
        }

        if (!_isShowing || CurrentStep is not { IsTry: false })
            return false;

        switch (key)
        {
            case Key.Enter:
                Next();
                return true;
            case Key.Back:
                Back();
                return true;
            case Key.Escape:
                Pause();
                return true;
            default:
                return false;
        }
    }

    public void OnFrame(DateTime now)
    {
        if (_advanceAt is not { } at || now < at)
            return;
        _advanceAt = null;
        Next();
    }

    public void Handle(in StartupSettled e)
    {
        _settled = true;
        OfferIfDue();
    }

    public void Handle(in DeckContentChanged e)
    {
        if (e.Deck is < 0 or > 1)
            return;

        var path = e.IsLoaded ? e.Track?.FilePath : null;
        _deckLoaded[e.Deck] = e.IsLoaded && e.Track is not null;
        _deckPaths[e.Deck] = path;

        if (CurrentStep is { Advance: TutorialAdvance.DeckLoaded } step
            && DeckMatches(step.AdvanceDeck, e.Deck)
            && e.IsLoaded
            && path is not null
            && !string.Equals(path, _stepStartPaths[e.Deck], StringComparison.Ordinal))
            Succeed();
    }

    public void Handle(in DeckPlayStateChanged e)
    {
        if (CurrentStep is { Advance: TutorialAdvance.DeckPlaying } step
            && DeckMatches(step.AdvanceDeck, e.Deck)
            && e.Phase == PlayPhase.Playing)
            Succeed();
    }

    public void Handle(in MarkerAdded e)
    {
        if (CurrentStep is { Advance: TutorialAdvance.MarkerAdded } step && DeckMatches(step.AdvanceDeck, e.Deck))
            Succeed();
    }

    private void Flatten()
    {
        for (var c = 0; c < _script.Chapters.Count; c++)
        {
            var chapter = _script.Chapters[c];
            _chapterIndex[chapter.Id] = c;
            _chapterFirstStep.Add(_steps.Count);
            foreach (var step in chapter.Steps)
            {
                _stepIndex[step.Id] = _steps.Count;
                _steps.Add(step);
                _chapterOfStep.Add(c);
            }
        }
    }

    private List<TutorialChapter> EssentialChapters() => _script.Chapters.Where(c => c.IsEssential).ToList();

    private bool IsDone(TutorialChapter chapter) => _done.Contains(chapter.Id, StringComparer.Ordinal);

    /// <summary>Shows <paramref name="index"/>, or first <c>load.pick</c> when its chapter needs a loaded Deck 1 and
    /// Deck 1 is empty.</summary>
    private void EnterAt(int index)
    {
        _detourReturn = NoStep;
        var chapter = _script.Chapters[_chapterOfStep[index]];
        if (chapter.Need == TutorialNeed.DeckLoaded
            && !_deckLoaded[Deck1]
            && _stepIndex.TryGetValue(LoadPickStepId, out var loadPick)
            && _chapterOfStep[loadPick] != _chapterOfStep[index])
        {
            _detourReturn = index;
            ShowStep(loadPick);
            return;
        }

        ShowStep(index);
    }

    private void ShowStep(int index)
    {
        _index = index;
        _isShowing = true;
        _isSucceeded = false;
        _advanceAt = null;
        _deckPaths.CopyTo(_stepStartPaths, 0);

        var step = _steps[index];
        if (step.ControlId is { } control)
            _faceplate?.Show(control, step.TargetDeck);

        Save(RunningStatus(), step.Id);
        RaiseStep();
    }

    private void EndChapter(int chapter)
    {
        var id = _script.Chapters[chapter].Id;
        if (!_done.Contains(id, StringComparer.Ordinal))
            _done.Add(id);

        if (_essentialRun)
        {
            var nextChapter = NextEssentialAfter(chapter);
            if (nextChapter != NoStep)
            {
                EnterAt(_chapterFirstStep[nextChapter]);
                return;
            }

            Hide();
            Save(TutorialStatus.Finished, null);
            Menu.Open(TourMenuMood.Finished);
            return;
        }

        Hide();
        Save(EssentialChapters().All(IsDone) ? TutorialStatus.Finished : RunningStatus(), null);
        OpenMenu();
    }

    private int NextEssentialAfter(int chapter)
    {
        for (var c = chapter + 1; c < _script.Chapters.Count; c++)
        {
            var candidate = _script.Chapters[c];
            if (candidate.IsEssential && (!_skipDone || !IsDone(candidate)))
                return c;
        }

        return NoStep;
    }

    private void Hide()
    {
        _advanceAt = null;
        _detourReturn = NoStep;
        if (!_isShowing)
            return;
        _isShowing = false;
        Raise(nameof(IsShowing));
    }

    /// <summary>A finished tour stays finished when a chapter is replayed; otherwise a running tour is in progress.</summary>
    private TutorialStatus RunningStatus() =>
        _progress.Status == TutorialStatus.Finished ? TutorialStatus.Finished : TutorialStatus.InProgress;

    private void Save(TutorialStatus status, string? stepId)
    {
        _progress = new TutorialProgress(status, stepId, _done.ToArray());
        _progressSavedHere = true;
        _sender.Send(new SaveTutorialProgress(_progress, new Origin(InterfaceIds.MainUI, "tour", "step")));
        Raise(nameof(Progress));
    }

    private void Succeed()
    {
        if (!_isShowing || _isSucceeded)
            return;
        _isSucceeded = true;
        _advanceAt = _clock.Now + _tryStepAdvanceDelay;
        Raise(nameof(IsSucceeded));
    }

    private bool DeckMatches(int wanted, int deck) => wanted == AnyDeck || wanted == deck;

    private void OnStageChanged()
    {
        AttachFaceplate();
        Raise(nameof(Mode));

        if (!_isShowing || CurrentStep is not { } step)
            return;

        var seen = step.Advance switch
        {
            TutorialAdvance.SearchOpened => _stage.IsSearchOpen,
            TutorialAdvance.SearchTyped => _stage.HasSearchQuery,
            TutorialAdvance.SearchClosed => !_stage.IsSearchOpen,
            TutorialAdvance.TunerOpened => TunerOpen(step.AdvanceDeck),
            TutorialAdvance.TunerClosed => !TunerOpen(step.AdvanceDeck),
            TutorialAdvance.FaceplateOpened => _stage.IsFaceplateOpen,
            TutorialAdvance.FaceplateClosed => !_stage.IsFaceplateOpen,
            _ => false,
        };
        if (seen)
            Succeed();
    }

    /// <summary>Deck -1: either deck's tuner.</summary>
    private bool TunerOpen(int deck) =>
        deck == AnyDeck ? _stage.IsTunerOpen(0) || _stage.IsTunerOpen(1) : _stage.IsTunerOpen(deck);

    private void AttachFaceplate()
    {
        if (_faceplate is not null || _stage.Faceplate is not { } faceplate)
            return;

        _faceplate = faceplate;
        _faceplate.Pressed += OnFaceplatePressed;
        if (_isShowing && CurrentStep is { ControlId: { } control } step)
            _faceplate.Show(control, step.TargetDeck);
    }

    private void OnFaceplatePressed(string controlId, int deck)
    {
        if (CurrentStep is { Advance: TutorialAdvance.ControlPressed } step
            && string.Equals(step.ControlId, controlId, StringComparison.Ordinal)
            && DeckMatches(step.AdvanceDeck, deck))
            Succeed();
    }

    private void OnProgressRead(Task<TutorialProgress> read)
    {
        var progress = read.IsCompletedSuccessfully ? read.Result : default;
        _appThread.Post(() => OnProgress(progress));
    }

    private void OnProgress(TutorialProgress progress)
    {
        _progressKnown = true;
        if (!_progressSavedHere)
        {
            _progress = progress with { DoneChapters = progress.DoneChapters ?? [] };
            _done.Clear();
            _done.AddRange(_progress.DoneChapters);
            Raise(nameof(Progress));
        }

        OfferIfDue();
    }

    private void OfferIfDue()
    {
        if (_offered || !_settled || !_progressKnown || !_offerOnFirstRun
            || _progress.Status != TutorialStatus.NotStarted)
            return;
        _offered = true;
        Menu.Open(TourMenuMood.Welcome);
    }

    private void RaiseStep()
    {
        Raise(nameof(IsShowing));
        Raise(nameof(CurrentStep));
        Raise(nameof(CurrentChapter));
        Raise(nameof(StepNumber));
        Raise(nameof(StepCount));
        Raise(nameof(IsSucceeded));
        Raise(nameof(Mode));
    }

    private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
