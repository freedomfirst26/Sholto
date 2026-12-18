namespace Sholto.Data;

/// <summary>How the magnet link between the two decks stands: no link, tempos close enough to snap, or snapped and holding.</summary>
public enum MagnetLink
{
    Off,
    Eligible,
    Locked,
}
