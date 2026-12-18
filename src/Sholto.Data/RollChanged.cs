namespace Sholto.Data;

/// <summary>A deck's beat-repeat roll was engaged or released.</summary>
public readonly record struct RollChanged(int Deck, bool On) : IStateEvent
{
    public int Slot => Deck;
}
