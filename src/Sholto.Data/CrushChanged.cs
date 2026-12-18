namespace Sholto.Data;

/// <summary>A deck's crush (bitcrusher) was engaged or released.</summary>
public readonly record struct CrushChanged(int Deck, bool On) : IStateEvent
{
    public int Slot => Deck;
}
