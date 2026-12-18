namespace Sholto.Data;

/// <summary>The sync-strip vocal-clash warning. BarsToClash is whole bars (rounded up) to the clash, 0 when Now; BeatsToClash is whole beats, set only under one bar away; ClashBars is the clash's length in bars (rest of it when Now); UnknownDeck is 1 or 2 for a deck without a vocal map, else 0. Published only when a field changes. State; Slot 0.</summary>
public readonly record struct VocalClashWarning(VocalClashState State, int BarsToClash, int BeatsToClash, int ClashBars, int UnknownDeck) : IStateEvent
{
    public int Slot => 0;
}
