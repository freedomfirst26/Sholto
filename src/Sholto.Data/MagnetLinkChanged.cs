namespace Sholto.Data;

/// <summary>The magnet link changed (the chain icon between the decks follows it). State.</summary>
public readonly record struct MagnetLinkChanged(MagnetLink Link) : IStateEvent
{
    public int Slot => 0;
}
