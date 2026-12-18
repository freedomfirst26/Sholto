namespace Sholto.Data;

/// <summary>A deck's trans (beat gate) was engaged or released.</summary>
public readonly record struct TransChanged(int Deck, bool On) : IStateEvent
{
    public int Slot => Deck;
}
