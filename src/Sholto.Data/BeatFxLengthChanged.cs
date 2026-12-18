namespace Sholto.Data;

/// <summary>The selected beat effect on a deck, and its length in beats (0.25 = 1/4 beat), changed. <see cref="EffectId"/> is
/// "echo", "roll" or "trans".</summary>
public readonly record struct BeatFxLengthChanged(int Deck, string EffectId, double Beats) : IStateEvent
{
    public int Slot => Deck;
}
