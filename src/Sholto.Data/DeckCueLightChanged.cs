namespace Sholto.Data;

/// <summary>Whether a deck's transport CUE button light is lit right now. The App owns the blinking: while
/// the deck is paused away from its cue point this alternates on every blink half period, so an interface
/// only mirrors it. State.</summary>
public readonly record struct DeckCueLightChanged(int Deck, bool On) : IStateEvent
{
    public int Slot => Deck;
}
