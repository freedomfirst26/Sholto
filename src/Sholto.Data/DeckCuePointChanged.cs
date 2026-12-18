namespace Sholto.Data;

/// <summary>Where a deck's cue point is, in track seconds: the one the DJ set, else the track's first downbeat
/// (or the start when no grid is known yet). Null while no track is loaded. State.</summary>
public readonly record struct DeckCuePointChanged(int Deck, double? PositionSec) : IStateEvent
{
    public int Slot => Deck;
}
