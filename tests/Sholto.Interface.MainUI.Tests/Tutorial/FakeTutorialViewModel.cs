using System.ComponentModel;
using Avalonia.Input;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>A tour whose <see cref="IsShowing"/> the test sets; it records the stage it was built over and does
/// nothing else.</summary>
internal sealed class FakeTutorialViewModel(ITutorialStage stage) : ITutorialViewModel
{
    private readonly ITutorialStage _stage = stage;
    private bool _isShowing;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ITutorialStage Stage => _stage;

    public TutorialRig.FakeMenu FakeMenu { get; } = new();

    public ITourMenuViewModel Menu => FakeMenu;

    public bool IsShowing
    {
        get => _isShowing;
        set
        {
            if (_isShowing == value) return;
            _isShowing = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsShowing)));
        }
    }

    public TutorialScript Script { get; } = new([]);

    public TutorialProgress Progress { get; } = new(TutorialStatus.NotStarted, null, []);

    public TutorialStep? CurrentStep => null;

    public TutorialChapter? CurrentChapter => null;

    public int StepNumber => 0;

    public int StepCount => 0;

    public bool IsSucceeded => false;

    public GuideStepMode Mode => GuideStepMode.Read;

    public bool IsMotionReduced => false;

    public TimeSpan PulsePeriod => TimeSpan.Zero;

    public void StartEssentials() { }

    public void StartChapter(string chapterId) { }

    public void Decline() { }

    public void Next() { }

    public void Back() { }

    public void Pause() { }

    public void OpenMenu() { }

    public void TargetMissing() { }

    public bool HandleKey(Key key, KeyModifiers modifiers) => false;
}
