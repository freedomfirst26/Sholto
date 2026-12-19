using System.ComponentModel;
using Avalonia.Input;
using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>The running tour, as the guide layer and the window's key handler see it.</summary>
public interface ITutorialViewModel : ITutorialRunner, INotifyPropertyChanged
{
    ITourMenuViewModel Menu { get; }

    /// <summary>A step is on screen.</summary>
    bool IsShowing { get; }

    TutorialStep? CurrentStep { get; }

    TutorialChapter? CurrentChapter { get; }

    /// <summary>1-based within the chapter.</summary>
    int StepNumber { get; }

    int StepCount { get; }

    /// <summary>A try step's move was seen; the check is showing.</summary>
    bool IsSucceeded { get; }

    /// <summary>Read, Try, or Bare for controller steps.</summary>
    GuideStepMode Mode { get; }

    bool IsMotionReduced { get; }

    TimeSpan PulsePeriod { get; }

    void Next();

    void Back();

    void Pause();

    /// <summary>Opens the menu: in the Finished mood when the tour is finished, else the Menu mood.</summary>
    void OpenMenu();

    /// <summary>The layer cannot find <see cref="CurrentStep"/>'s target: skip the step.</summary>
    void TargetMissing();

    /// <summary>The tour's keys (F1, and Enter / Backspace / Esc on a read step). True means handled.</summary>
    bool HandleKey(Key key, KeyModifiers modifiers);
}
