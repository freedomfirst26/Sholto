using System.ComponentModel;
using Avalonia.Input;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>A tour view model the guide layer can bind to: the test sets the step, mode and success by hand, and the
/// fake records what the layer asks of it (Next, Back, Pause, TargetMissing).</summary>
internal sealed class FakeTutorialViewModel : ITutorialViewModel
{
    private TutorialStep? _step;
    private TutorialChapter? _chapter;
    private GuideStepMode _mode = GuideStepMode.Read;
    private bool _succeeded;

    public event PropertyChangedEventHandler? PropertyChanged;

    public TutorialScript Script { get; } = new([]);

    public TutorialProgress Progress => new(TutorialStatus.InProgress, _step?.Id, []);

    public ITourMenuViewModel Menu => throw new NotSupportedException("the guide layer never opens the menu");

    public bool IsShowing => _step is not null;

    public TutorialStep? CurrentStep => _step;

    public TutorialChapter? CurrentChapter => _chapter;

    public int StepNumber { get; private set; }

    public int StepCount => _chapter?.Steps.Count ?? 0;

    public bool IsSucceeded => _succeeded;

    public GuideStepMode Mode => _mode;

    public bool IsMotionReduced => true;

    public TimeSpan PulsePeriod => TimeSpan.FromMilliseconds(1100);

    public int TargetMissingCalls { get; private set; }

    public int NextCalls { get; private set; }

    public int BackCalls { get; private set; }

    public int PauseCalls { get; private set; }

    /// <summary>Shows step <paramref name="number"/> (1-based) of <paramref name="chapter"/>, as a read or try step
    /// by the step's own advance, or bare.</summary>
    public void Show(TutorialChapter chapter, int number, bool bare = false)
    {
        _chapter = chapter;
        _step = chapter.Steps[number - 1];
        StepNumber = number;
        _mode = bare ? GuideStepMode.Bare : _step.IsTry ? GuideStepMode.Try : GuideStepMode.Read;
        _succeeded = false;
        RaiseAll();
    }

    public void Succeed()
    {
        _succeeded = true;
        Raise(nameof(IsSucceeded));
    }

    public void Hide()
    {
        _step = null;
        _chapter = null;
        RaiseAll();
    }

    public void StartEssentials() { }

    public void StartChapter(string chapterId) { }

    public void Decline() { }

    public void Next() => NextCalls++;

    public void Back() => BackCalls++;

    public void Pause() => PauseCalls++;

    public void OpenMenu() { }

    public void TargetMissing() => TargetMissingCalls++;

    public bool HandleKey(Key key, KeyModifiers modifiers) => false;

    private void RaiseAll()
    {
        foreach (var name in new[] { nameof(CurrentChapter), nameof(StepNumber), nameof(StepCount), nameof(Mode),
                     nameof(IsSucceeded), nameof(IsShowing), nameof(CurrentStep) })
            Raise(name);
    }

    private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
