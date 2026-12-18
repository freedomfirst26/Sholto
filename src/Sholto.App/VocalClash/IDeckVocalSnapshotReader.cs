using Sholto.App.Decks;

namespace Sholto.App.VocalClash;

/// <summary>Reads a <see cref="DeckVocalSnapshot"/> from a deck session. App thread; allocates nothing.</summary>
public interface IDeckVocalSnapshotReader
{
    DeckVocalSnapshot Read(IDeckSession deck);
}
