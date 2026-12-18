using System.ComponentModel;
using Avalonia.Media;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>One of the two LOAD TO slots in the Glance header: a platter that spins while its deck plays (an empty deck shows a ghost record half out of the slot's left edge) with
/// a ring of the time left, the deck's title and, on the second line, its key and tempo, or the warning
/// a load would raise. The slot is the target (a load goes here), the fit reference, in caution (the target is
/// playing) or armed (the first replace press is made).</summary>
public interface IDeckSlotViewModel : INotifyPropertyChanged
{
    /// <summary>The deck's number as the person knows it, 1 or 2.</summary>
    int Number { get; }

    bool IsLoaded { get; }

    bool IsPlaying { get; }

    /// <summary>A load goes to this deck.</summary>
    bool IsTarget { get; }

    /// <summary>The other deck is the target and this one is what the list is fitted to.</summary>
    bool IsReference { get; }

    /// <summary>The target deck is playing, so a load would replace it. False once the replace is armed.</summary>
    bool IsCaution { get; }

    /// <summary>The first replace press is made and a second within 3 s replaces the playing deck.</summary>
    bool IsArmed { get; }

    /// <summary>The track's title, or "Empty".</summary>
    string Title { get; }

    /// <summary>Camelot code, "8A"; empty before key analysis lands.</summary>
    string Camelot { get; }

    /// <summary>The deck's own key colour, drawn behind <see cref="Camelot"/>.</summary>
    IBrush? KeyBrush { get; }

    /// <summary>The tempo heard to one decimal, "128.0"; empty when the track has none.</summary>
    string BpmText { get; }

    /// <summary>The slot is loaded, playing and has under 45 s left at the deck's speed: the ring turns red.</summary>
    bool IsLow { get; }

    /// <summary>"Playing": the caution line, without a time.</summary>
    string CautionText { get; }

    /// <summary>"⇧2 again to replace": the armed line. "Click again to replace" when search is mouse-only.</summary>
    string ArmedText { get; }

    /// <summary>"⇧", the Shift key that loads onto this slot, shown before its number; empty when search is mouse-only.</summary>
    string ShiftMark { get; }

    /// <summary>"DECK 2 · empty": the empty slot's first line, whole.</summary>
    string EmptyTitle { get; }

    /// <summary>The opacity of the whole slot: the empty-slot opacity option while it is empty and not the target
    /// (so it reads as nothing loaded), 1 otherwise.</summary>
    double EmptyOpacity { get; }

    /// <summary>The time beside the play or pause mark: "−3:12" left while playing, "1:05" in while paused; empty when
    /// nothing is loaded.</summary>
    string TimeText { get; }

    /// <summary>Line two shows key and tempo.</summary>
    bool ShowStats { get; }

    bool ShowCaution { get; }

    bool ShowArmed { get; }

    /// <summary>The share of the track still to play, 0 to 1, in whole steps of the ring. Moves with <see cref="Changed"/>.</summary>
    double RemainingFraction { get; }

    /// <summary>How far the platter has turned, 0 up to (not including) 1, in whole degrees. One turn is one bar.
    /// Stays at 0 under reduced motion. Moves with <see cref="Changed"/>.</summary>
    double SpinTurns { get; }

    /// <summary>Raised when something the platter draws moved: a state, a ring step or a degree of spin.</summary>
    event Action? Changed;
}
