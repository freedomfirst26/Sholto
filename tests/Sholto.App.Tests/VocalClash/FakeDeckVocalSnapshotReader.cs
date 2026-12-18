using Sholto.App.Decks;
using Sholto.App.VocalClash;

namespace Sholto.App.Tests;

/// <summary>Returns the snapshot a test scripted for each deck session.</summary>
internal sealed class FakeDeckVocalSnapshotReader : IDeckVocalSnapshotReader
{
    private readonly Dictionary<IDeckSession, DeckVocalSnapshot> _snapshots = [];

    public void Set(IDeckSession deck, DeckVocalSnapshot snapshot) => _snapshots[deck] = snapshot;

    public DeckVocalSnapshot Read(IDeckSession deck) => _snapshots[deck];
}
