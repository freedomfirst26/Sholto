namespace Sholto.Data;

/// <summary>The clash spans on one deck's waveform, in that deck's track seconds. Published only when the deck's spans change (count, Live, or a bound moving 0.05 s or more). Shared by reference; do not modify. State; Slot = Deck.</summary>
public readonly record struct VocalClashSpansChanged(int Deck, VocalClashSpan[] Spans) : IStateEvent
{
    public int Slot => Deck;
}
