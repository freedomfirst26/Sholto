using System.ComponentModel;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The phase meter strip between the decks: each deck's beat in its bar and the offset between the decks' beats.</summary>
public interface IPhaseMeterViewModel : INotifyPropertyChanged
{
    /// <summary>1..BeatsPerBar; 0 when the deck has no grid at the playhead.</summary>
    int Deck1BeatInBar { get; }
    int Deck1BeatsPerBar { get; }
    int Deck2BeatInBar { get; }
    int Deck2BeatsPerBar { get; }

    /// <summary>Both decks have a grid at the playhead and a tempo, so the offset means something.</summary>
    bool HasOffset { get; }

    /// <summary>The nudge to the nearest downbeat alignment, in beats, within half a bar (positive: right, negative: left).</summary>
    double OffsetBeats { get; }
    double OffsetMs { get; }

    /// <summary>The deck being nudged, 1 or 2.</summary>
    int NudgedDeck { get; }

    /// <summary>The magnet is holding the decks in time: the meter shows green.</summary>
    bool Locked { get; }

    /// <summary>The strip shows its contents: both decks are playing, or the magnet holds a lock. Otherwise it draws nothing.</summary>
    bool ShowMeter { get; }

    /// <summary>The offset as text, "+12 ms"; empty when there is none.</summary>
    string OffsetText { get; }

    /// <summary>Words for the hover: who is ahead and by how much, or why there is no reading.</summary>
    string OffsetTooltip { get; }
}
